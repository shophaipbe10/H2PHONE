import type { Edge, Node } from '@xyflow/react'
import type { AdbFlowNodeData, AdbNodeConfig, AdbNodeType, AdbWorkflowEdge, AdbWorkflowNode } from '@/types/workFlow.type'
import type { ArrangeColumnCount } from './_components/FlowToolbar'
import { getNodeLabel } from './constants'

export type WorkflowNode = Node<AdbFlowNodeData, 'adbNode'>

export const initialNodes: WorkflowNode[] = [
  {
    id: 'start',
    type: 'adbNode',
    position: { x: 120, y: 120 },
    data: {
      label: getNodeLabel('start'),
      actionText: 'Bắt đầu',
      type: 'start',
      config: {},
    },
  },
]

export const initialEdges: Edge[] = []

export const workflowEdgeStyle = {
  stroke: '#34D399',
  strokeWidth: 2,
  strokeDasharray: '6 6',
}

export const cloneConfig = <T,>(value: T): T => {
  try {
    return structuredClone(value)
  } catch {
    return JSON.parse(JSON.stringify(value || {}))
  }
}

export const createEdgeId = (source?: string | null, target?: string | null, sourceHandle?: string | null) => {
  return `xy-edge__${source || 'unknown'}-${sourceHandle || 'default'}-${target || 'unknown'}`
}

export const normalizeEdge = (edge: Edge): Edge => ({
  ...edge,
  type: edge.type || 'smoothstep',
  animated: edge.animated ?? true,
  style: {
    ...workflowEdgeStyle,
    ...(edge.style || {}),
  },
})

export const arrangeNodes = (nodes: WorkflowNode[], edges: Edge[], columnCount: ArrangeColumnCount): WorkflowNode[] => {
  const nodeById = new Map(nodes.map((node) => [node.id, node]))
  const targetsBySource = new Map<string, string[]>()

  edges.forEach((edge) => {
    if (!nodeById.has(edge.source) || !nodeById.has(edge.target)) return
    targetsBySource.set(edge.source, [...(targetsBySource.get(edge.source) || []), edge.target])
  })

  const orderedNodes: WorkflowNode[] = []
  const visited = new Set<string>()
  const visit = (nodeId: string) => {
    if (visited.has(nodeId)) return
    const node = nodeById.get(nodeId)
    if (!node) return

    visited.add(nodeId)
    orderedNodes.push(node)
    ;(targetsBySource.get(nodeId) || []).forEach(visit)
  }

  const startNode = nodes.find((node) => node.data.type === 'start')
  if (startNode) visit(startNode.id)
  nodes.forEach((node) => visit(node.id))

  const rows: WorkflowNode[][] = []
  let normalRow: WorkflowNode[] = []
  const flushNormalRow = () => {
    if (normalRow.length > 0) rows.push(normalRow)
    normalRow = []
  }

  orderedNodes.forEach((node) => {
    if (node.data.type === 'start' || node.data.type === 'end') {
      flushNormalRow()
      rows.push([node])
      return
    }

    normalRow.push(node)
    if (normalRow.length === columnCount) flushNormalRow()
  })
  flushNormalRow()

  const canvasCenterX = 400
  const horizontalGap = 80
  const positions = new Map<string, { x: number; y: number }>()

  rows.forEach((row, rowIndex) => {
    const widths = row.map((node) => node.measured?.width || (node.data.type === 'start' || node.data.type === 'end' ? 74 : 190))
    const totalWidth = widths.reduce((sum, width) => sum + width, 0) + horizontalGap * (row.length - 1)
    let x = canvasCenterX - totalWidth / 2

    row.forEach((node, nodeIndex) => {
      positions.set(node.id, { x, y: 120 + rowIndex * 140 })
      x += widths[nodeIndex] + horizontalGap
    })
  })

  return nodes.map((node) => ({ ...node, position: positions.get(node.id) || node.position }))
}

export const isRemovedNodeType = (type?: string) => type === 'delay'

export const normalizeJoinFlowConfig = (config: AdbNodeConfig): AdbNodeConfig => ({
  delaySeconds: config.delaySeconds,
  joinFlow: config.joinFlow,
})

export const normalizeNodeConfigForPayload = (config: any = {}) => {
  const nextConfig = { ...config }
  delete nextConfig.delayMs
  delete nextConfig.timeoutMs
  return nextConfig
}

export const normalizeNodeConfigForForm = (config: any = {}) => {
  const nextConfig = { ...config }

  if (typeof nextConfig.delayMs === 'number' && typeof nextConfig.delaySeconds !== 'number') {
    nextConfig.delaySeconds = nextConfig.delayMs / 1000
  }

  if (typeof nextConfig.timeoutMs === 'number' && typeof nextConfig.timeoutSeconds !== 'number') {
    nextConfig.timeoutSeconds = nextConfig.timeoutMs / 1000
  }

  delete nextConfig.delayMs
  delete nextConfig.timeoutMs
  return nextConfig
}

const getNodeSize = (node: WorkflowNode) => ({
  width: node.measured?.width || (node.data.type === 'start' || node.data.type === 'end' ? 74 : 190),
  height: node.measured?.height || (node.data.type === 'start' || node.data.type === 'end' ? 74 : 64),
})

export const getNewNodePosition = (nodes: WorkflowNode[], type: AdbNodeType) => {
  if (nodes.length === 0) return { x: 420, y: 120 }

  const endNodes = nodes.filter((node) => node.data.type === 'end')
  const candidates = endNodes.length > 0 ? endNodes : nodes
  const anchorNode = candidates.reduce((lowestNode, node) => {
    const lowestBottom = lowestNode.position.y + getNodeSize(lowestNode).height
    const nodeBottom = node.position.y + getNodeSize(node).height
    return nodeBottom > lowestBottom ? node : lowestNode
  })

  const anchorSize = getNodeSize(anchorNode)
  const newNodeWidth = type === 'start' || type === 'end' ? 74 : 190

  return {
    x: anchorNode.position.x + (anchorSize.width - newNodeWidth) / 2,
    y: anchorNode.position.y + anchorSize.height + 60,
  }
}

const getActiveGraph = (nodes: WorkflowNode[], edges: Edge[]) => {
  const activeNodes = nodes.filter((node) => !isRemovedNodeType(node.data.type))
  const activeNodeIds = new Set(activeNodes.map((node) => node.id))
  const activeEdges = edges.filter((edge) => activeNodeIds.has(edge.source) && activeNodeIds.has(edge.target))
  return { nodes: activeNodes, edges: activeEdges }
}

const orderNodesByEdges = (nodes: WorkflowNode[], edges: Edge[]) => {
  const startNode = nodes.find((node) => node.data.type === 'start')
  if (!startNode) return { nodes }

  const nodeMap = new Map(nodes.map((node) => [node.id, node]))
  const orderedNodes: WorkflowNode[] = []
  const visited = new Set<string>()
  let currentNode: WorkflowNode | undefined = startNode
  let error: string | undefined

  while (currentNode) {
    if (visited.has(currentNode.id)) {
      error = `Luồng chạy bị lặp vòng tại bước: ${currentNode.data.label}`
      break
    }

    visited.add(currentNode.id)
    orderedNodes.push(currentNode)
    const nextEdge = edges.find((edge) => edge.source === currentNode?.id)
    if (!nextEdge) break

    currentNode = nodeMap.get(nextEdge.target)
    if (!currentNode) {
      error = `Không tìm thấy bước đích: ${nextEdge.target}`
      break
    }
  }

  return {
    nodes: [...orderedNodes, ...nodes.filter((node) => !visited.has(node.id))],
    error,
  }
}

export const buildWorkflowPayload = (nodes: WorkflowNode[], edges: Edge[]) => {
  const activeGraph = getActiveGraph(nodes, edges)
  const ordered = orderNodesByEdges(activeGraph.nodes, activeGraph.edges)
  const workflowNodes: AdbWorkflowNode[] = ordered.nodes.map((node) => ({
    id: node.id,
    type: node.data.type,
    actionText: node.data.actionText?.trim() || getNodeLabel(node.data.type, node.data.config),
    position: node.position,
    config: normalizeNodeConfigForPayload(node.data.type === 'join_flow'
      ? normalizeJoinFlowConfig(node.data.config || {})
      : node.data.config || {}),
  }))
  const workflowEdges: AdbWorkflowEdge[] = activeGraph.edges.map((edge) => ({
    id: edge.id,
    source: edge.source,
    sourceHandle: edge.sourceHandle,
    target: edge.target,
  }))

  return { nodes: workflowNodes, edges: workflowEdges, error: ordered.error }
}

export const getWorkflowValidationError = (nodes: WorkflowNode[], edges: Edge[], currentWorkflowId?: string) => {
  const activeGraph = getActiveGraph(nodes, edges)
  const hasStart = activeGraph.nodes.some((node) => node.data.type === 'start')

  if (!hasStart) return 'Luồng chạy phải có bước bắt đầu'
  if (activeGraph.nodes.length <= 1) return 'Luồng chạy chưa có bước xử lý'
  if (activeGraph.edges.length === 0) return 'Các bước trong luồng chạy chưa được kết nối'

  const startNode = activeGraph.nodes.find((node) => node.data.type === 'start')
  if (!startNode) return 'Không tìm thấy bước bắt đầu'
  if (!activeGraph.edges.some((edge) => edge.source === startNode.id)) {
    return 'Bước bắt đầu chưa được nối với bước tiếp theo'
  }

  for (const node of activeGraph.nodes) {
    if (node.data.type === 'workflow_cycle') {
      const workflowCycle = node.data.config?.workflowCycle
      if (workflowCycle?.autoContinueNextDay && !workflowCycle.waitingWorkflowId?.trim())
        return 'Node Vòng lặp cần chọn Workflow chạy tiếp khi bật Chạy tiếp sang ngày mới'
      if (workflowCycle?.enableChildWorkflowTrigger && !workflowCycle.triggerRule?.scheduleGroupId?.trim())
        return 'Node Vòng lặp cần chọn tên lượt khi bật Kích hoạt luồng con theo bước'
    }
    if (node.data.type === 'proxy') {
      const proxy = node.data.config?.proxy
      if (proxy?.action !== 'get' && proxy?.action !== 'set' && proxy?.action !== 'get_and_set')
        return 'Node Proxy cần chọn Lấy, Gắn hoặc Lấy và gắn'
      if (proxy.action === 'set' && !proxy.value?.trim())
        return 'Node Proxy cần nhập biến, IP:port hoặc :0 để gắn'
    }
    if (node.data.type !== 'join_flow') continue
    const workflowIds = node.data.config?.joinFlow?.workflowIds
    if (!workflowIds?.length || workflowIds.length > 20 || workflowIds.some((id) => !id?.trim()))
      return 'Node Nối Flow cần chọn từ 1 đến 20 flow hợp lệ'
    if (currentWorkflowId && workflowIds.includes(currentWorkflowId))
      return 'Node Nối Flow không thể chọn chính flow đang chỉnh sửa'
  }

  const sourceCount = new Map<string, number>()
  activeGraph.edges.forEach((edge) => sourceCount.set(edge.source, (sourceCount.get(edge.source) || 0) + 1))
  const multipleOutputNode = activeGraph.nodes.find((node) => (sourceCount.get(node.id) || 0) > 1)

  return multipleOutputNode
    ? `Bước "${multipleOutputNode.data.label}" đang nối ra nhiều hơn một luồng`
    : undefined
}
