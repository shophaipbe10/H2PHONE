import { useCallback, useMemo, useRef, useState } from 'react'
import {
  ReactFlow,
  addEdge,
  applyEdgeChanges,
  applyNodeChanges,
  Background,
  ConnectionLineType,
  Controls,
  type Connection,
  type Edge,
  type EdgeChange,
  type Node,
  type NodeChange,
  type NodeTypes,
  type ReactFlowInstance,
} from '@xyflow/react'
import '@xyflow/react/dist/style.css'
import { Drawer, Form, message, Modal, Tooltip } from 'antd'
import { CloseOutlined, DeleteOutlined, FileAddOutlined } from '@ant-design/icons'
import './workflow.css'

import AdbFlowNode from './_components/AdbFlowNode'
import NodePalette from './_components/NodePalette'
import NodeConfigPanel from './_components/NodeConfigPanel'
import FlowToolbar, { type ArrangeColumnCount } from './_components/FlowToolbar'
import WorkflowRunModal from './_components/WorkflowRunModal'
import WorkflowSaveModal from './_components/WorkflowSaveModal'
import { DEFAULT_NODE_CONFIG, getNodeLabel } from './constants'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import GradientButton from '@/components/GradientButton'

import type { AdbFlowNodeData, AdbNodeConfig, AdbNodeType, AdbWorkflowEdge, AdbWorkflowNode } from '../../types/workFlow.type'
import {
  useGetWorkflowsQuery,
  useDeleteWorkflowMutation,
  useRunWorkflowMutation,
  useSaveWorkflowMutation,
  useUpdateWorkflowMutation,
} from '@/services/workFlow.service'
import { useGetDevicesQuery } from '@/services/devices.service'
import { getDeviceKey } from '@/pages/DevicePage/helper'
import { notiError } from '@/utils/notiError'

type WorkflowNode = Node<AdbFlowNodeData, 'adbNode'>

const initialNodes: WorkflowNode[] = [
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

const initialEdges: Edge[] = []

const workflowEdgeStyle = {
  stroke: '#34D399',
  strokeWidth: 2,
  strokeDasharray: '6 6',
}

const cloneConfig = <T,>(value: T): T => {
  try {
    return structuredClone(value)
  } catch {
    return JSON.parse(JSON.stringify(value || {}))
  }
}

const createEdgeId = (source?: string | null, target?: string | null, sourceHandle?: string | null) => {
  return `xy-edge__${source || 'unknown'}-${sourceHandle || 'default'}-${target || 'unknown'}`
}

const normalizeEdge = (edge: Edge): Edge => {
  return {
    ...edge,
    type: edge.type || 'smoothstep',
    animated: edge.animated ?? true,
    style: {
      ...workflowEdgeStyle,
      ...(edge.style || {}),
    },
  }
}

const arrangeNodes = (nodes: WorkflowNode[], edges: Edge[], columnCount: ArrangeColumnCount): WorkflowNode[] => {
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

const isRemovedNodeType = (type?: string) => {
  return type === 'delay'
}

const normalizeNodeConfigForPayload = (config: any = {}) => {
  const nextConfig = {
    ...config,
  }

  delete nextConfig.delayMs
  delete nextConfig.timeoutMs

  return nextConfig
}

const normalizeNodeConfigForForm = (config: any = {}) => {
  const nextConfig = {
    ...config,
  }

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

const getNewNodePosition = (nodes: WorkflowNode[], type: AdbNodeType) => {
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

export default function WorkFlowPage() {
  const [workflowPickerForm] = Form.useForm<{ workflowId?: string }>()
  const nodeTypes = useMemo<NodeTypes>(
    () => ({
      adbNode: AdbFlowNode,
    }),
    [],
  )

  const [nodes, setNodesState] = useState<WorkflowNode[]>(initialNodes)
  const [edges, setEdgesState] = useState<Edge[]>(initialEdges)

  const nodesRef = useRef<WorkflowNode[]>(initialNodes)
  const edgesRef = useRef<Edge[]>(initialEdges)
  const importInputRef = useRef<HTMLInputElement | null>(null)
  const reactFlowRef = useRef<ReactFlowInstance<WorkflowNode, Edge> | null>(null)

  const [selectedNodeId, setSelectedNodeId] = useState<string | null>(null)

  const [selectedWorkflowId, setSelectedWorkflowId] = useState<string | undefined>()
  const [workflowName, setWorkflowName] = useState('')
  const [runModalOpen, setRunModalOpen] = useState(false)
  const [saveModalOpen, setSaveModalOpen] = useState(false)
  const [nodePaletteOpen, setNodePaletteOpen] = useState(false)

  const { data: workflows = [], isLoading: isLoadingWorkflows } = useGetWorkflowsQuery()
  const { data: devices = [], isLoading: isLoadingDevices, isFetching: isFetchingDevices } = useGetDevicesQuery()
  const [saveWorkflow, { isLoading: isSaving }] = useSaveWorkflowMutation()
  const [updateWorkflow, { isLoading: isUpdating }] = useUpdateWorkflowMutation()
  const [runWorkflow, { isLoading: isRunning }] = useRunWorkflowMutation()
  const [deleteWorkflow, { isLoading: isDeleting }] = useDeleteWorkflowMutation()

  const setNodes = useCallback((next: WorkflowNode[] | ((prev: WorkflowNode[]) => WorkflowNode[])) => {
    const nextNodes = typeof next === 'function' ? next(nodesRef.current) : next

    nodesRef.current = nextNodes
    setNodesState(nextNodes)
  }, [])

  const setEdges = useCallback((next: Edge[] | ((prev: Edge[]) => Edge[])) => {
    const nextEdges = typeof next === 'function' ? next(edgesRef.current) : next

    edgesRef.current = nextEdges
    setEdgesState(nextEdges)
  }, [])

  const selectedNode = useMemo(() => {
    return nodes.find((node) => node.id === selectedNodeId) || null
  }, [nodes, selectedNodeId])

  const workflowOptions = useMemo(() => {
    return workflows.map((item) => ({
      label: item.name,
      value: item.id,
    }))
  }, [workflows])

  const deviceOptions = useMemo(() => {
    return devices
      .map((device) => getDeviceKey(device))
      .filter(Boolean)
      .map((deviceId) => ({ label: deviceId, value: deviceId }))
  }, [devices])

  const normalizedEdges = useMemo(() => {
    return edges.map(normalizeEdge)
  }, [edges])

  const saveLoading = isSaving || isUpdating

  const onNodesChange = useCallback(
    (changes: NodeChange<WorkflowNode>[]) => {
      setNodes((prevNodes) => applyNodeChanges(changes, prevNodes))
    },
    [setNodes],
  )

  const onEdgesChange = useCallback(
    (changes: EdgeChange<Edge>[]) => {
      setEdges((prevEdges) => applyEdgeChanges(changes, prevEdges))
    },
    [setEdges],
  )

  const onConnect = useCallback(
    (connection: Connection) => {
      if (!connection.source || !connection.target) return

      setEdges((prevEdges) => {
        const sourceHandleAlreadyConnected = prevEdges.some(
          (edge) => edge.source === connection.source && (edge.sourceHandle || null) === (connection.sourceHandle || null),
        )
        if (sourceHandleAlreadyConnected) {
          message.warning('Cổng ra này đã được nối với một node khác')
          return prevEdges
        }

        const existed = prevEdges.some((edge) => edge.source === connection.source && edge.target === connection.target)

        if (existed) {
          message.warning('Luồng này đã được nối rồi')
          return prevEdges
        }

        return addEdge(
          normalizeEdge({
            ...connection,
            id: createEdgeId(connection.source, connection.target, connection.sourceHandle),
          } as Edge),
          prevEdges,
        )
      })
    },
    [setEdges],
  )

  const handleArrangeNodes = useCallback(
    (columnCount: ArrangeColumnCount) => {
      setNodes(arrangeNodes(nodesRef.current, edgesRef.current, columnCount))
      window.requestAnimationFrame(() => reactFlowRef.current?.fitView({ padding: 0.15, duration: 300 }))
    },
    [setNodes],
  )

  const handleAddNode = (type: AdbNodeType, optionLabel?: string, optionConfig?: AdbNodeConfig) => {
    const id = `${type}_${Date.now()}`
    const label = optionLabel || getNodeLabel(type)

    const newNode: WorkflowNode = {
      id,
      type: 'adbNode',
      position: getNewNodePosition(nodesRef.current, type),
      data: {
        label,
        actionText: label,
        type,
        config: cloneConfig(optionConfig || DEFAULT_NODE_CONFIG[type] || {}),
      },
    }

    setNodes((prev) => [...prev, newNode])
    setSelectedNodeId(id)
  }

  const handleChangeNode = (
    nodeId: string,
    values: {
      actionText?: string
      config?: AdbNodeConfig
    },
  ) => {
    setNodes((prevNodes) => {
      return prevNodes.map((node) => {
        if (node.id !== nodeId && values.config?.isCycleCompletionNode && node.data.config?.isCycleCompletionNode) {
          return {
            ...node,
            data: {
              ...node.data,
              config: {
                ...node.data.config,
                isCycleCompletionNode: false,
              },
            },
          }
        }

        if (node.id !== nodeId) return node

        const nextData: AdbFlowNodeData = {
          ...node.data,
        }

        if (Object.prototype.hasOwnProperty.call(values, 'actionText')) {
          nextData.actionText = values.actionText
        }

        if (values.config) {
          nextData.config = normalizeNodeConfigForPayload({
            ...(node.data.config || {}),
            ...values.config,
          })
        }

        return {
          ...node,
          data: nextData,
        }
      })
    })
  }

  const handleDeleteNode = (nodeId: string) => {
    if (nodeId === 'start') {
      message.warning('Không thể xoá node bắt đầu')
      return
    }

    setNodes((prev) => prev.filter((node) => node.id !== nodeId))
    setEdges((prev) => prev.filter((edge) => edge.source !== nodeId && edge.target !== nodeId))
    setSelectedNodeId(null)
  }

  const buildOrderedNodesByEdges = (latestNodes: WorkflowNode[], latestEdges: Edge[]) => {
    const startNode = latestNodes.find((node) => node.data.type === 'start')

    if (!startNode) {
      return latestNodes
    }

    const nodeMap = new Map(latestNodes.map((node) => [node.id, node]))
    const orderedNodes: WorkflowNode[] = []
    const visited = new Set<string>()

    let currentNode: WorkflowNode | undefined = startNode

    while (currentNode) {
      if (visited.has(currentNode.id)) {
        message.error(`Workflow bị lặp vòng tại node: ${currentNode.data.label}`)
        break
      }

      visited.add(currentNode.id)
      orderedNodes.push(currentNode)

      const nextEdge = latestEdges.find((edge) => edge.source === currentNode?.id)

      if (!nextEdge) {
        break
      }

      currentNode = nodeMap.get(nextEdge.target)

      if (!currentNode) {
        message.error(`Không tìm thấy node target: ${nextEdge.target}`)
        break
      }
    }

    const remainingNodes = latestNodes.filter((node) => !visited.has(node.id))

    return [...orderedNodes, ...remainingNodes]
  }

  const buildWorkflowPayload = () => {
    const latestNodes = nodesRef.current.filter((node) => !isRemovedNodeType(node.data.type))
    const latestNodeIds = new Set(latestNodes.map((node) => node.id))

    const latestEdges = edgesRef.current.filter((edge) => {
      return latestNodeIds.has(edge.source) && latestNodeIds.has(edge.target)
    })

    const orderedNodes = buildOrderedNodesByEdges(latestNodes, latestEdges)

    const workflowNodes: AdbWorkflowNode[] = orderedNodes.map((node) => ({
      id: node.id,
      type: node.data.type,
      actionText: node.data.actionText?.trim() || getNodeLabel(node.data.type, node.data.config),
      position: node.position,
      config: normalizeNodeConfigForPayload(node.data.config || {}),
    }))

    const workflowEdges: AdbWorkflowEdge[] = latestEdges.map((edge) => ({
      id: edge.id,
      source: edge.source,
      sourceHandle: edge.sourceHandle,
      target: edge.target,
    }))

    return {
      nodes: workflowNodes,
      edges: workflowEdges,
    }
  }

  const validateWorkflow = () => {
    const latestNodes = nodesRef.current.filter((node) => !isRemovedNodeType(node.data.type))
    const latestNodeIds = new Set(latestNodes.map((node) => node.id))

    const latestEdges = edgesRef.current.filter((edge) => {
      return latestNodeIds.has(edge.source) && latestNodeIds.has(edge.target)
    })

    const hasStart = latestNodes.some((node) => node.data.type === 'start')

    if (!hasStart) {
      message.error('Workflow phải có node bắt đầu')
      return false
    }

    if (latestNodes.length <= 1) {
      message.error('Workflow chưa có node xử lý')
      return false
    }

    if (latestEdges.length === 0) {
      message.error('Workflow chưa nối luồng chạy')
      return false
    }

    const startNode = latestNodes.find((node) => node.data.type === 'start')

    if (!startNode) {
      message.error('Không tìm thấy node bắt đầu')
      return false
    }

    const firstEdge = latestEdges.find((edge) => edge.source === startNode.id)

    if (!firstEdge) {
      message.error('Node bắt đầu chưa được nối với node tiếp theo')
      return false
    }

    const sourceCountMap = new Map<string, number>()

    latestEdges.forEach((edge) => {
      sourceCountMap.set(edge.source, (sourceCountMap.get(edge.source) || 0) + 1)
    })

    const multipleOutputNode = latestNodes.find((node) => {
      return (sourceCountMap.get(node.id) || 0) > 1
    })

    if (multipleOutputNode) {
      message.error(`Node "${multipleOutputNode.data.label}" đang nối ra nhiều hơn 1 luồng`)
      return false
    }

    return true
  }

  const handleSelectWorkflow = (workflowId?: string) => {
    setSelectedWorkflowId(workflowId)
    setSelectedNodeId(null)

    if (!workflowId) return

    const workflow = workflows.find((item) => item.id === workflowId)

    if (!workflow) {
      message.error('Không tìm thấy workflow')
      return
    }

    const nextNodes: WorkflowNode[] = workflow.nodes
      .filter((node: any) => !isRemovedNodeType(node.type))
      .map((node) => {
        const config = normalizeNodeConfigForForm(cloneConfig(node.config || {}))
        const label = getNodeLabel(node.type, config)

        return {
          id: node.id,
          type: 'adbNode',
          position: node.position,
          data: {
            label,
            actionText: node.actionText || label,
            type: node.type,
            config,
          },
        }
      })

    const validNodeIds = new Set(nextNodes.map((node) => node.id))

    const nextEdges: Edge[] = workflow.edges
      .filter((edge) => validNodeIds.has(edge.source) && validNodeIds.has(edge.target))
      .map((edge) =>
        normalizeEdge({
          id: edge.id || createEdgeId(edge.source, edge.target),
          source: edge.source,
          sourceHandle: edge.sourceHandle,
          target: edge.target,
        } as Edge),
      )

    setWorkflowName(workflow.name)
    setNodes(nextNodes.length > 0 ? nextNodes : initialNodes)
    setEdges(nextEdges)

    message.success(`Đã load workflow: ${workflow.name}`)
  }

  const handleNewWorkflow = () => {
    setSelectedWorkflowId(undefined)
    setWorkflowName('')
    setSelectedNodeId(null)
    setNodes(initialNodes)
    setEdges([])
    message.success('Đã tạo workflow mới')
  }

  const handleRun = async () => {
    if (!validateWorkflow()) return

    setRunModalOpen(true)
  }

  const handleCloseRunModal = () => {
    setRunModalOpen(false)
  }

  const handleConfirmRun = async (deviceId: string) => {
    if (!validateWorkflow()) return

    const payload = buildWorkflowPayload()

    console.log('RUN_PAYLOAD:', payload)

    try {
      const result = await runWorkflow({
        deviceIds: [deviceId],
        nodes: payload.nodes,
        edges: payload.edges,
        runMode: 'sequential',
      }).unwrap()

      console.log('RUN_WORKFLOW_RESULT:', result)
      message.success(result?.message || 'Đã chạy workflow')
      handleCloseRunModal()
    } catch (error: any) {
      notiError(error, 'Chạy workflow thất bại')
    }
  }

  const handleSave = async () => {
    if (!validateWorkflow()) return

    setSaveModalOpen(true)
  }

  const handleSubmitWorkflow = async (nextWorkflowName: string) => {
    const payload = buildWorkflowPayload()

    console.log('SAVE_PAYLOAD:', payload)

    try {
      if (selectedWorkflowId) {
        const updated = await updateWorkflow({
          id: selectedWorkflowId,
          name: nextWorkflowName,
          nodes: payload.nodes,
          edges: payload.edges,
        }).unwrap()

        setWorkflowName(updated.name)
        setSaveModalOpen(false)
        message.success('Đã cập nhật workflow')
        return
      }

      const saved = await saveWorkflow({
        name: nextWorkflowName,
        nodes: payload.nodes,
        edges: payload.edges,
      }).unwrap()

      setSelectedWorkflowId(saved.id)
      setWorkflowName(saved.name)
      setSaveModalOpen(false)
      message.success('Đã lưu workflow vào file JSON')
    } catch (error: any) {
      notiError(error, 'Lưu workflow thất bại')
    }
  }

  const handleExport = () => {
    const payload = buildWorkflowPayload()
    const exported = { name: workflowName.trim() || 'Workflow', ...payload }
    const blob = new Blob([JSON.stringify(exported, null, 2)], { type: 'application/json;charset=utf-8' })
    const url = URL.createObjectURL(blob)
    const anchor = document.createElement('a')
    const safeName = exported.name.replace(/[\\/:*?"<>|]+/g, '-').trim() || 'workflow'
    anchor.href = url
    anchor.download = `${safeName}.json`
    anchor.click()
    URL.revokeObjectURL(url)
    message.success('Đã xuất file JSON workflow')
  }

  const handleImport = async (event: React.ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (!file) return

    try {
      const imported = JSON.parse(await file.text()) as { name?: unknown; nodes?: unknown; edges?: unknown }
      if (!Array.isArray(imported.nodes) || !Array.isArray(imported.edges)) throw new Error('JSON phải có nodes và edges dạng danh sách')
      if (imported.nodes.some((node: any) => !node?.id || !node?.type || !node?.position)) throw new Error('JSON chứa node không hợp lệ')
      if (imported.edges.some((edge: any) => !edge?.source || !edge?.target)) throw new Error('JSON chứa đường nối không hợp lệ')

      const nextNodes: WorkflowNode[] = (imported.nodes as AdbWorkflowNode[])
        .filter((node) => !isRemovedNodeType(node.type))
        .map((node) => {
          const config = normalizeNodeConfigForForm(cloneConfig(node.config || {}))
          const label = getNodeLabel(node.type, config)
          return {
            id: node.id,
            type: 'adbNode',
            position: node.position,
            data: { label, actionText: node.actionText || label, type: node.type, config },
          }
        })
      const nodeIds = new Set(nextNodes.map((node) => node.id))
      const nextEdges = (imported.edges as AdbWorkflowEdge[])
        .filter((edge) => nodeIds.has(edge.source) && nodeIds.has(edge.target))
        .map((edge) =>
          normalizeEdge({
            id: edge.id || createEdgeId(edge.source, edge.target, edge.sourceHandle),
            source: edge.source,
            sourceHandle: edge.sourceHandle,
            target: edge.target,
          } as Edge),
        )
      if (!nextNodes.some((node) => node.data.type === 'start')) throw new Error('Workflow nhập vào phải có node bắt đầu')

      setSelectedWorkflowId(undefined)
      workflowPickerForm.setFieldValue('workflowId', undefined)
      setWorkflowName(typeof imported.name === 'string' ? imported.name.trim() : file.name.replace(/\.json$/i, ''))
      setSelectedNodeId(null)
      setNodes(nextNodes)
      setEdges(nextEdges)
      message.success('Đã nhập workflow từ JSON\nBấm Lưu để tạo workflow mới')
    } catch (error: any) {
      notiError(error, 'Không nhập được file JSON')
    }
  }

  const handleDeleteWorkflow = () => {
    if (!selectedWorkflowId) return
    Modal.confirm({
      title: 'Xóa workflow?',
      content: `Workflow “${workflowName || 'đang chọn'}” sẽ bị xóa và không thể khôi phục.`,
      okText: 'Xóa workflow',
      cancelText: 'Hủy',
      okButtonProps: { danger: true, loading: isDeleting },
      async onOk() {
        try {
          await deleteWorkflow(selectedWorkflowId).unwrap()
          workflowPickerForm.setFieldValue('workflowId', undefined)
          handleNewWorkflow()
          message.success('Đã xóa workflow')
        } catch (error: any) {
          notiError(error, 'Xóa workflow thất bại')
          throw error
        }
      },
    })
  }

  return (
    <div className="flex flex-col overflow-hidden rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99] lg:h-[calc(100vh-82px)] lg:flex-row">
      <div className="hidden h-full lg:block">
        <NodePalette onAddNode={handleAddNode} />
      </div>

      <Drawer
        rootClassName="workflow-mobile-palette"
        title={
          <div className="flex w-full items-center justify-between gap-3">
            <span className="font-bold text-[var(--text-primary)]">Chọn ADB Node</span>
            <button
              type="button"
              onClick={() => setNodePaletteOpen(false)}
              aria-label="Đóng danh sách node"
              className="flex h-9 w-9 shrink-0 items-center justify-center rounded-lg border border-red-200 bg-red-50 text-red-600 transition hover:border-red-400 hover:bg-red-100"
            >
              <CloseOutlined />
            </button>
          </div>
        }
        placement="left"
        width="min(320px, 88vw)"
        open={nodePaletteOpen}
        onClose={() => setNodePaletteOpen(false)}
        closable={false}
        destroyOnHidden
        className="lg:hidden"
        styles={{ body: { padding: 0, overflow: 'hidden' } }}
      >
        <NodePalette
          onAddNode={(type, label, config) => {
            handleAddNode(type, label, config)
            setNodePaletteOpen(false)
          }}
        />
      </Drawer>

      <div className="relative flex min-w-0 flex-1 flex-col lg:h-auto lg:min-h-0">
        <input ref={importInputRef} type="file" accept="application/json,.json" className="hidden" onChange={handleImport} />

        <div className="z-10 flex shrink-0 flex-col items-start gap-2 border-b border-[var(--border-default)] bg-white/95 p-3 backdrop-blur-sm sm:p-4">
          <FlowToolbar
            onRun={handleRun}
            onSave={handleSave}
            onExport={handleExport}
            onImport={() => importInputRef.current?.click()}
            onArrange={handleArrangeNodes}
            onOpenNodePalette={() => setNodePaletteOpen(true)}
            runLoading={isRunning}
            saveLoading={saveLoading}
          />

          <div className="flex w-full items-center justify-start gap-2">
            <Form
              form={workflowPickerForm}
              className="workflow-picker-form min-w-0 flex-1 sm:max-w-[300px] [&_.ant-form-item]:!mb-0 [&_.ant-select-single]:!h-10"
            >
              <FloatingField
                name="workflowId"
                label="Chọn workflow"
                type="select"
                value={selectedWorkflowId}
                options={workflowOptions}
                onChange={(value) => handleSelectWorkflow(value as string | undefined)}
                style={STYLES.DEFAULT}
                config={{ loading: isLoadingWorkflows, allowClear: true, select: { showSearch: true } }}
              />
            </Form>

            <Tooltip title="Tạo flow mới">
              <GradientButton
                aria-label="Tạo flow mới"
                variant="secondary"
                icon={<FileAddOutlined />}
                onClick={handleNewWorkflow}
                className="!w-10 !p-0"
              />
            </Tooltip>
            <Tooltip title="Xóa flow">
              <GradientButton
                aria-label="Xóa flow"
                variant="danger"
                icon={<DeleteOutlined />}
                loading={isDeleting}
                disabled={!selectedWorkflowId || isDeleting}
                onClick={handleDeleteWorkflow}
                className="!w-10 !p-0"
              />
            </Tooltip>
          </div>
        </div>

        <div className="relative h-[460px] min-h-[460px] w-full shrink-0 lg:h-auto lg:min-h-0 lg:flex-1">
          <ReactFlow<WorkflowNode, Edge>
            nodes={nodes}
            edges={normalizedEdges}
            nodeTypes={nodeTypes}
            onNodesChange={onNodesChange}
            onEdgesChange={onEdgesChange}
            onConnect={onConnect}
            onInit={(instance) => {
              reactFlowRef.current = instance
              window.requestAnimationFrame(() => {
                window.requestAnimationFrame(() => instance.fitView({ padding: 0.2 }))
              })
            }}
            fitView
            onNodeClick={(_, node) => setSelectedNodeId(node.id)}
            onPaneClick={() => setSelectedNodeId(null)}
            deleteKeyCode={['Delete']}
            edgesFocusable
            connectionLineType={ConnectionLineType.SmoothStep}
            className="adb-workflow"
            style={{ width: '100%', height: '100%' }}
            defaultEdgeOptions={{
              type: 'smoothstep',
              animated: true,
              style: workflowEdgeStyle,
            }}
          >
            <Background color="#1E293B" gap={22} size={1} />
            <Controls className="workflow-canvas-controls" />
          </ReactFlow>
        </div>
      </div>

      <NodeConfigPanel
        selectedNode={selectedNode}
        onChangeNode={handleChangeNode}
        onDeleteNode={handleDeleteNode}
        workflowOptions={workflowOptions}
      />

      <WorkflowRunModal
        open={runModalOpen}
        workflowName={workflowName}
        deviceOptions={deviceOptions}
        devicesLoading={isLoadingDevices || isFetchingDevices}
        loading={isRunning}
        onClose={handleCloseRunModal}
        onRun={handleConfirmRun}
      />

      <WorkflowSaveModal
        open={saveModalOpen}
        defaultValue={workflowName}
        isUpdate={!!selectedWorkflowId}
        loading={saveLoading}
        onClose={() => setSaveModalOpen(false)}
        onSubmit={handleSubmitWorkflow}
      />
    </div>
  )
}
