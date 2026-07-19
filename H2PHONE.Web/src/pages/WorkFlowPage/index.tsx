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
} from '@xyflow/react'
import '@xyflow/react/dist/style.css'
import { Form, message } from 'antd'
import './workflow.css'

import AdbFlowNode from './_components/AdbFlowNode'
import NodePalette from './_components/NodePalette'
import NodeConfigPanel from './_components/NodeConfigPanel'
import FlowToolbar from './_components/FlowToolbar'
import WorkflowRunModal from './_components/WorkflowRunModal'
import WorkflowSaveModal from './_components/WorkflowSaveModal'
import { DEFAULT_NODE_CONFIG, getNodeLabel } from './constants'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import GradientButton from '@/components/GradientButton'

import type { AdbFlowNodeData, AdbNodeConfig, AdbNodeType, AdbWorkflowEdge, AdbWorkflowNode } from '../../types/workFlow.type'
import {
  useGetWorkflowsQuery,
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

const createEdgeId = (source?: string | null, target?: string | null) => {
  return `xy-edge__${source || 'unknown'}-${target || 'unknown'}`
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

  const [selectedNodeId, setSelectedNodeId] = useState<string | null>(null)

  const [selectedWorkflowId, setSelectedWorkflowId] = useState<string | undefined>()
  const [workflowName, setWorkflowName] = useState('')
  const [runModalOpen, setRunModalOpen] = useState(false)
  const [saveModalOpen, setSaveModalOpen] = useState(false)

  const { data: workflows = [], isLoading: isLoadingWorkflows } = useGetWorkflowsQuery()
  const { data: devices = [], isLoading: isLoadingDevices, isFetching: isFetchingDevices } = useGetDevicesQuery()
  const [saveWorkflow, { isLoading: isSaving }] = useSaveWorkflowMutation()
  const [updateWorkflow, { isLoading: isUpdating }] = useUpdateWorkflowMutation()
  const [runWorkflow, { isLoading: isRunning }] = useRunWorkflowMutation()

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
        const existed = prevEdges.some((edge) => edge.source === connection.source && edge.target === connection.target)

        if (existed) {
          message.warning('Luồng này đã được nối rồi')
          return prevEdges
        }

        return addEdge(
          normalizeEdge({
            ...connection,
            id: createEdgeId(connection.source, connection.target),
          } as Edge),
          prevEdges,
        )
      })
    },
    [setEdges],
  )

  const handleAddNode = (type: AdbNodeType, optionLabel?: string, optionConfig?: AdbNodeConfig) => {
    const id = `${type}_${Date.now()}`
    const label = optionLabel || getNodeLabel(type)

    const newNode: WorkflowNode = {
      id,
      type: 'adbNode',
      position: {
        x: 420,
        y: 120 + nodesRef.current.length * 110,
      },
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

  const handleExport = async () => {
    const payload = buildWorkflowPayload()

    console.log('EXPORT_PAYLOAD:', payload)

    await navigator.clipboard.writeText(JSON.stringify(payload, null, 2))
    message.success('Đã copy JSON workflow')
  }

  return (
    <div className="flex h-[calc(100vh-82px)] overflow-hidden rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99]">
      <NodePalette onAddNode={handleAddNode} />

      <div className="relative min-w-0 flex-1">
        <FlowToolbar onRun={handleRun} onSave={handleSave} onExport={handleExport} runLoading={isRunning} saveLoading={saveLoading} />

        <div className="absolute right-4 top-4 z-10 flex items-center gap-2">
          <Form
            form={workflowPickerForm}
            className="workflow-picker-form min-w-[260px] [&_.ant-form-item]:!mb-0 [&_.ant-select-single]:!h-10"
          >
            <FloatingField
              name="workflowId"
              label="Chọn workflow đã lưu"
              type="select"
              value={selectedWorkflowId}
              options={workflowOptions}
              onChange={(value) => handleSelectWorkflow(value as string | undefined)}
              style={STYLES.DEFAULT}
              config={{ loading: isLoadingWorkflows, allowClear: true, select: { showSearch: true } }}
            />
          </Form>

          <GradientButton variant="neutral" onClick={handleNewWorkflow} className="h-10 border border-[#AAD6FF] hover:border-[#2350DB]">
            Mới
          </GradientButton>
        </div>

        <ReactFlow<WorkflowNode, Edge>
          nodes={nodes}
          edges={normalizedEdges}
          nodeTypes={nodeTypes}
          onNodesChange={onNodesChange}
          onEdgesChange={onEdgesChange}
          onConnect={onConnect}
          fitView
          onNodeClick={(_, node) => setSelectedNodeId(node.id)}
          onPaneClick={() => setSelectedNodeId(null)}
          deleteKeyCode={['Delete']}
          edgesFocusable
          connectionLineType={ConnectionLineType.SmoothStep}
          className="adb-workflow"
          defaultEdgeOptions={{
            type: 'smoothstep',
            animated: true,
            style: workflowEdgeStyle,
          }}
        >
          <Background color="#1E293B" gap={22} size={1} />
          <Controls className="!border !border-[#1E293B] !bg-[#0B1220]" />
        </ReactFlow>
      </div>

      <NodeConfigPanel selectedNode={selectedNode} onChangeNode={handleChangeNode} onDeleteNode={handleDeleteNode} />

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
