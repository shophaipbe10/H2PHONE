import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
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
  type NodeChange,
  type NodeTypes,
  type ReactFlowInstance,
} from '@xyflow/react'
import '@xyflow/react/dist/style.css'
import { Drawer, message } from 'antd'
import { CloseOutlined } from '@ant-design/icons'
import './workflow.css'

import AdbFlowNode from './_components/AdbFlowNode'
import NodePalette from './_components/NodePalette'
import NodeConfigPanel from './_components/NodeConfigPanel'
import FlowToolbar, { type ArrangeColumnCount } from './_components/FlowToolbar'
import WorkflowExportModal from './_components/WorkflowExportModal'
import WorkflowRunModal from './_components/WorkflowRunModal'
import WorkflowSaveModal from './_components/WorkflowSaveModal'
import WorkflowFolderManager from './_components/WorkflowFolderManager'
import { DEFAULT_NODE_CONFIG, getNodeLabel } from './constants'
import ActionButton from '@/components/ActionButton'
import { useDeleteConfirmAction } from '@/hooks/useDeleteConfirmAction'

import type { AdbFlowNodeData, AdbNodeConfig, AdbNodeType, AdbWorkflowEdge, AdbWorkflowNode } from '../../types/workFlow.type'
import {
  useGetWorkflowsQuery,
  useGetWorkflowFoldersQuery,
  useDeleteWorkflowMutation,
  useRunWorkflowMutation,
  useSaveWorkflowMutation,
  useUpdateWorkflowMutation,
} from '@/services/workFlow.service'
import { useGetDevicesQuery } from '@/services/devices.service'
import { getDeviceKey } from '@/utils/device'
import { notiError } from '@/utils/notiError'
import { getGroupedWorkflowOptions } from '@/utils/workflowOptions'
import {
  arrangeNodes,
  buildWorkflowPayload as createWorkflowPayload,
  cloneConfig,
  createEdgeId,
  getNewNodePosition,
  getWorkflowValidationError,
  initialEdges,
  initialNodes,
  isRemovedNodeType,
  normalizeEdge,
  normalizeNodeConfigForForm,
  normalizeNodeConfigForPayload,
  workflowEdgeStyle,
  type WorkflowNode,
} from './helper'

export default function WorkFlowPage() {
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
  const workflowCanvasRef = useRef<HTMLDivElement | null>(null)
  const workflowCanvasActiveRef = useRef(false)
  const reactFlowRef = useRef<ReactFlowInstance<WorkflowNode, Edge> | null>(null)
  const workflowClipboardRef = useRef<{ nodes: WorkflowNode[]; edges: Edge[]; pasteCount: number } | null>(null)

  const [selectedNodeId, setSelectedNodeId] = useState<string | null>(null)

  const [selectedWorkflowId, setSelectedWorkflowId] = useState<string | undefined>()
  const [workflowName, setWorkflowName] = useState('')
  const [runModalOpen, setRunModalOpen] = useState(false)
  const [saveModalOpen, setSaveModalOpen] = useState(false)
  const [folderTreeOpen, setFolderTreeOpen] = useState(false)
  const [sidebarTab, setSidebarTab] = useState<'flows' | 'steps'>('flows')
  const [exportModalOpen, setExportModalOpen] = useState(false)
  const [nodePaletteOpen, setNodePaletteOpen] = useState(false)

  const { data: workflows = [], isLoading: isLoadingWorkflows } = useGetWorkflowsQuery()
  const { data: folders = [], isLoading: isLoadingFolders } = useGetWorkflowFoldersQuery()
  const { data: devices = [], isLoading: isLoadingDevices, isFetching: isFetchingDevices } = useGetDevicesQuery()
  const [saveWorkflow, { isLoading: isSaving }] = useSaveWorkflowMutation()
  const [updateWorkflow, { isLoading: isUpdating }] = useUpdateWorkflowMutation()
  const [runWorkflow, { isLoading: isRunning }] = useRunWorkflowMutation()
  const [deleteWorkflow, { isLoading: isDeleting }] = useDeleteWorkflowMutation()
  const { confirmDelete } = useDeleteConfirmAction()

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
    return getGroupedWorkflowOptions(workflows, folders)
  }, [workflows, folders])

  const defaultExportWorkflowIds = useMemo(() => (selectedWorkflowId ? [selectedWorkflowId] : []), [selectedWorkflowId])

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
          message.warning('Cổng ra này đã được nối với một bước khác')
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
        if (
          node.id !== nodeId &&
          ((values.config?.isCycleCompletionNode && node.data.config?.isCycleCompletionNode) ||
            (values.config?.isChildWorkflowTriggerNode && node.data.config?.isChildWorkflowTriggerNode))
        ) {
          return {
            ...node,
            data: {
              ...node.data,
              config: {
                ...node.data.config,
                ...(values.config?.isCycleCompletionNode ? { isCycleCompletionNode: false } : {}),
                ...(values.config?.isChildWorkflowTriggerNode ? { isChildWorkflowTriggerNode: false } : {}),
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
      message.warning('Không thể xoá bước bắt đầu')
      return
    }

    setNodes((prev) => prev.filter((node) => node.id !== nodeId))
    setEdges((prev) => prev.filter((edge) => edge.source !== nodeId && edge.target !== nodeId))
    setSelectedNodeId(null)
  }

  const buildWorkflowPayload = () => {
    const payload = createWorkflowPayload(nodesRef.current, edgesRef.current)
    if (payload.error) message.error(payload.error)
    return { nodes: payload.nodes, edges: payload.edges }
  }

  const validateWorkflow = () => {
    const error = getWorkflowValidationError(nodesRef.current, edgesRef.current, selectedWorkflowId)
    if (error) message.error(error)
    return !error
  }

  const handleSelectWorkflow = (workflowId?: string) => {
    setSelectedWorkflowId(workflowId)
    setSelectedNodeId(null)

    if (!workflowId) return

    const workflow = workflows.find((item) => item.id === workflowId)

    if (!workflow) {
      message.error('Không tìm thấy luồng chạy')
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

    message.success(`Đã tải luồng chạy: ${workflow.name}`)
  }

  const handleNewWorkflow = () => {
    setSelectedWorkflowId(undefined)
    setWorkflowName('')
    setSelectedNodeId(null)
    setNodes(initialNodes)
    setEdges([])
    message.success('Đã tạo luồng chạy mới')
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

    try {
      const result = await runWorkflow({
        deviceIds: [deviceId],
        nodes: payload.nodes,
        edges: payload.edges,
        runMode: 'sequential',
      }).unwrap()

      message.success(result?.message || 'Đã chạy luồng')
      handleCloseRunModal()
    } catch (error: any) {
      notiError(error, 'Chạy luồng thất bại')
    }
  }

  const handleSave = async () => {
    if (!validateWorkflow()) return

    setSaveModalOpen(true)
  }

  const handleSubmitWorkflow = async (nextWorkflowName: string) => {
    const payload = buildWorkflowPayload()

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
        message.success('Đã cập nhật luồng chạy')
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
      message.success('Đã lưu luồng chạy vào tệp JSON')
    } catch (error: any) {
      notiError(error, 'Lưu luồng chạy thất bại')
    }
  }

  const handleCopyWorkflow = async () => {
    if (!selectedWorkflowId || !validateWorkflow()) return

    const originalName = workflowName.trim() || 'Workflow'
    const copyNameBase = `${originalName} (Bản sao)`
    const existingNames = new Set(workflows.map((item) => item.name.trim().toLocaleLowerCase()))
    let copyName = copyNameBase
    let copyIndex = 2

    while (existingNames.has(copyName.toLocaleLowerCase())) {
      copyName = `${copyNameBase} ${copyIndex}`
      copyIndex += 1
    }

    const payload = buildWorkflowPayload()

    try {
      const saved = await saveWorkflow({ name: copyName, ...payload }).unwrap()
      setSelectedWorkflowId(saved.id)
      setWorkflowName(saved.name)
      message.success('Đã sao chép luồng chạy')
    } catch (error: any) {
      notiError(error, 'Sao chép luồng chạy thất bại')
    }
  }

  const copySelectedNodesToClipboard = useCallback((showMessage = true) => {
    const canvasSelection = nodesRef.current.filter((node) => node.selected)
    const selectedNodes = canvasSelection.filter((node) => node.data.type !== 'start' && node.data.type !== 'end')

    if (selectedNodes.length === 0) {
      if (canvasSelection.length > 0) {
        message.warning('Không thể sao chép bước Bắt đầu hoặc Kết thúc')
      }

      return false
    }

    const selectedNodeIds = new Set(selectedNodes.map((node) => node.id))
    workflowClipboardRef.current = {
      nodes: selectedNodes.map((node) => ({
        ...node,
        selected: false,
        dragging: false,
        data: {
          ...node.data,
          config: cloneConfig(node.data.config || {}),
        },
      })),
      edges: edgesRef.current
        .filter((edge) => selectedNodeIds.has(edge.source) && selectedNodeIds.has(edge.target))
        .map((edge) => ({ ...edge, selected: false })),
      pasteCount: 0,
    }

    if (showMessage) message.success(`Đã sao chép ${selectedNodes.length} bước, nhấn Ctrl+V để dán`)
    return true
  }, [])

  const pasteCopiedNodes = useCallback(() => {
    const clipboard = workflowClipboardRef.current
    if (!clipboard || clipboard.nodes.length === 0) return false

    clipboard.pasteCount += 1
    const pasteOffset = clipboard.pasteCount * 40
    const usedNodeIds = new Set(nodesRef.current.map((node) => node.id))
    let nextTimestamp = Date.now()
    const copiedNodeIds = new Map<string, string>()
    const copiedNodes = clipboard.nodes.map((node) => {
      let nextId = `${node.data.type}_${nextTimestamp++}`
      while (usedNodeIds.has(nextId)) nextId = `${node.data.type}_${nextTimestamp++}`
      usedNodeIds.add(nextId)
      copiedNodeIds.set(node.id, nextId)

      return {
        ...node,
        id: nextId,
        position: {
          x: node.position.x + pasteOffset,
          y: node.position.y + pasteOffset,
        },
        selected: true,
        dragging: false,
        data: {
          ...node.data,
          config: cloneConfig(node.data.config || {}),
        },
      }
    })
    const copiedEdges = clipboard.edges.map((edge) => {
      const source = copiedNodeIds.get(edge.source) as string
      const target = copiedNodeIds.get(edge.target) as string
      return normalizeEdge({
        ...edge,
        id: createEdgeId(source, target, edge.sourceHandle),
        source,
        target,
        selected: false,
      })
    })

    setNodes((currentNodes) => [...currentNodes.map((node) => ({ ...node, selected: false })), ...copiedNodes])
    setEdges((currentEdges) => [...currentEdges.map((edge) => ({ ...edge, selected: false })), ...copiedEdges])
    setSelectedNodeId(copiedNodes.length === 1 ? copiedNodes[0].id : null)
    message.success(`Đã dán ${copiedNodes.length} bước`)
    return true
  }, [setEdges, setNodes])

  useEffect(() => {
    const handlePointerDown = (event: PointerEvent) => {
      workflowCanvasActiveRef.current = Boolean(event.target instanceof Node && workflowCanvasRef.current?.contains(event.target))
    }

    const handleClipboardShortcut = (event: KeyboardEvent) => {
      if ((!event.ctrlKey && !event.metaKey) || event.altKey) return

      const target = event.target as HTMLElement | null
      const isEditableTarget =
        target instanceof HTMLInputElement ||
        target instanceof HTMLTextAreaElement ||
        target instanceof HTMLSelectElement ||
        target?.isContentEditable
      if (isEditableTarget) return

      const key = event.key.toLocaleLowerCase()
      if (key === 'c') {
        const selection = window.getSelection()
        const selectedText = selection?.toString() ?? ''
        if (selectedText.length > 0) {
          if (workflowCanvasActiveRef.current) {
            message.warning('Không sao chép node vì đang chọn văn bản')
          }

          return
        }

        if (!workflowCanvasActiveRef.current) return
        if (copySelectedNodesToClipboard()) event.preventDefault()
        return
      }

      if (key === 'v' && workflowCanvasActiveRef.current && pasteCopiedNodes()) event.preventDefault()
    }

    document.addEventListener('pointerdown', handlePointerDown, true)
    window.addEventListener('keydown', handleClipboardShortcut)
    return () => {
      document.removeEventListener('pointerdown', handlePointerDown, true)
      window.removeEventListener('keydown', handleClipboardShortcut)
    }
  }, [copySelectedNodesToClipboard, pasteCopiedNodes])

  const handleExport = () => {
    if (workflows.length === 0) {
      message.warning('Chưa có luồng chạy đã lưu để xuất')
      return
    }

    setExportModalOpen(true)
  }

  const handleConfirmExport = (workflowIds: string[]) => {
    const selectedWorkflows = workflows.filter((item) => workflowIds.includes(item.id))
    if (selectedWorkflows.length === 0) {
      message.warning('Vui lòng chọn ít nhất một luồng chạy')
      return
    }

    const exportedWorkflows = selectedWorkflows.map(({ name, nodes, edges }) => ({ name, nodes, edges }))
    const exported =
      exportedWorkflows.length === 1
        ? exportedWorkflows[0]
        : {
            version: 1,
            exportedAt: new Date().toISOString(),
            workflows: exportedWorkflows,
          }
    const blob = new Blob([JSON.stringify(exported, null, 2)], { type: 'application/json;charset=utf-8' })
    const url = URL.createObjectURL(blob)
    const anchor = document.createElement('a')
    const safeName =
      exportedWorkflows.length === 1
        ? exportedWorkflows[0].name.replace(/[\\/:*?"<>|]+/g, '-').trim() || 'workflow'
        : `workflows-${new Date().toISOString().slice(0, 10)}`
    anchor.href = url
    anchor.download = `${safeName}.json`
    anchor.click()
    URL.revokeObjectURL(url)
    setExportModalOpen(false)
    message.success(`Đã xuất ${selectedWorkflows.length} luồng chạy`)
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
      setWorkflowName(typeof imported.name === 'string' ? imported.name.trim() : file.name.replace(/\.json$/i, ''))
      setSelectedNodeId(null)
      setNodes(nextNodes)
      setEdges(nextEdges)
      message.success('Đã nhập luồng chạy từ JSON\nBấm Lưu để tạo luồng chạy mới')
    } catch (error: any) {
      notiError(error, 'Không nhập được file JSON')
    }
  }

  const handleDeleteWorkflow = () => {
    if (!selectedWorkflowId) return

    const workflowId = selectedWorkflowId
    const selectedWorkflowName = workflowName
    confirmDelete({
      title: 'Xóa luồng chạy?',
      description: (
        <>
          Luồng <strong>“{selectedWorkflowName || 'đang chọn'}”</strong> sẽ bị xoá và không thể khôi phục.
        </>
      ),
      confirmText: 'Xóa luồng chạy',
      onConfirm: async () => {
        try {
          await deleteWorkflow(workflowId).unwrap()
          handleNewWorkflow()
          message.success('Đã xóa luồng chạy')
        } catch (error: unknown) {
          notiError(error, 'Xóa luồng chạy thất bại')
          return false
        }
      },
    })
  }

  return (
    <div className="flex flex-col overflow-hidden rounded-2xl border border-[#AAD6FF] bg-white shadow-[0px_4px_4px_0px_#ACC9FF99] 2xl:h-[calc(100vh-82px)] 2xl:flex-row">
      <div className="hidden h-full w-[260px] shrink-0 flex-col border-r border-[var(--border-default)] 2xl:flex">
        <div className="flex h-[52px] shrink-0 gap-1 border-b border-[var(--border-default)] bg-slate-50 p-2">
          <button type="button" onClick={() => setSidebarTab('flows')} className={`flex-1 rounded-lg px-2 py-2 text-sm font-semibold ${sidebarTab === 'flows' ? 'bg-blue-600 text-white shadow-sm' : 'text-[var(--text-secondary)] hover:bg-blue-50'}`}>Luồng chạy</button>
          <button type="button" onClick={() => setSidebarTab('steps')} className={`flex-1 rounded-lg px-2 py-2 text-sm font-semibold ${sidebarTab === 'steps' ? 'bg-blue-600 text-white shadow-sm' : 'text-[var(--text-secondary)] hover:bg-blue-50'}`}>Bước ADB</button>
        </div>
        <div className="min-h-0 flex-1">
          {sidebarTab === 'flows' ? (
            <WorkflowFolderManager folders={folders} workflows={workflows} loading={isLoadingWorkflows || isLoadingFolders} selectedWorkflowId={selectedWorkflowId} onOpenWorkflow={handleSelectWorkflow} />
          ) : (
            <NodePalette onAddNode={handleAddNode} />
          )}
        </div>
      </div>

      <Drawer
        rootClassName="workflow-mobile-palette"
        title={
          <div className="flex w-full items-center justify-between gap-3">
            <span className="font-bold text-[var(--text-primary)]">Chọn bước ADB</span>
            <button
              type="button"
              onClick={() => setNodePaletteOpen(false)}
              aria-label="Đóng danh sách bước"
              className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg border border-red-200 bg-red-50 text-xs text-red-600 transition hover:border-red-400 hover:bg-red-100"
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
        className="2xl:hidden"
        styles={{ body: { padding: 0, overflow: 'hidden' } }}
      >
        <NodePalette
          onAddNode={(type, label, config) => {
            handleAddNode(type, label, config)
            setNodePaletteOpen(false)
          }}
        />
      </Drawer>

      <Drawer
        rootClassName="workflow-mobile-folders"
        title={
          <div className="flex w-full items-center justify-between gap-3">
            <span className="font-bold text-[var(--text-primary)]">Luồng chạy</span>
            <button
              type="button"
              onClick={() => setFolderTreeOpen(false)}
              aria-label="Đóng danh sách luồng chạy"
              className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg border border-red-200 bg-red-50 text-xs text-red-600 transition hover:border-red-400 hover:bg-red-100"
            >
              <CloseOutlined />
            </button>
          </div>
        }
        placement="left"
        width="min(320px, 88vw)"
        open={folderTreeOpen}
        onClose={() => setFolderTreeOpen(false)}
        closable={false}
        destroyOnHidden
        className="2xl:hidden"
        styles={{ body: { padding: 0, overflow: 'hidden' } }}
      >
        <WorkflowFolderManager folders={folders} workflows={workflows} loading={isLoadingWorkflows || isLoadingFolders} selectedWorkflowId={selectedWorkflowId} onOpenWorkflow={handleSelectWorkflow} onClose={() => setFolderTreeOpen(false)} />
      </Drawer>


      <div className="relative flex min-w-0 flex-1 flex-col 2xl:h-auto 2xl:min-h-0">
        <input ref={importInputRef} type="file" accept="application/json,.json" className="hidden" onChange={handleImport} />

        <div className="z-10 flex shrink-0 flex-col items-start justify-center gap-2 border-b border-[var(--border-default)] bg-white/95 p-3 backdrop-blur-sm sm:p-4 2xl:h-[128px]">
          <FlowToolbar
            workflowName={workflowName}
            onRun={handleRun}
            onSave={handleSave}
            onCopy={handleCopyWorkflow}
            onExport={handleExport}
            onImport={() => importInputRef.current?.click()}
            onArrange={handleArrangeNodes}
            onOpenNodePalette={() => setNodePaletteOpen(true)}
            onOpenWorkflowFolders={() => setFolderTreeOpen(true)}
            onNewWorkflow={handleNewWorkflow}
            onDeleteWorkflow={handleDeleteWorkflow}
            runLoading={isRunning}
            saveLoading={saveLoading}
            copyDisabled={!selectedWorkflowId}
            deleteDisabled={!selectedWorkflowId || isDeleting}
            deleteLoading={isDeleting}
          />
        </div>

        <div ref={workflowCanvasRef} className="relative h-[460px] min-h-[460px] w-full shrink-0 2xl:h-auto 2xl:min-h-0 2xl:flex-1">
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
            onNodeClick={(event, node) => {
              setSelectedNodeId(event.ctrlKey || event.metaKey ? null : node.id)
            }}
            onPaneClick={() => setSelectedNodeId(null)}
            onSelectionStart={() => setSelectedNodeId(null)}
            selectionKeyCode={['Control', 'Meta']}
            multiSelectionKeyCode={['Control', 'Meta']}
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

      <WorkflowExportModal
        open={exportModalOpen}
        workflowOptions={workflowOptions}
        defaultWorkflowIds={defaultExportWorkflowIds}
        onClose={() => setExportModalOpen(false)}
        onExport={handleConfirmExport}
      />
    </div>
  )
}
