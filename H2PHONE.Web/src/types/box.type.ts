export type BoxStatus = {
  connected: boolean
  portName: string | null
  channels: number[]
  boardPresent: boolean[]
  temperature: number | null
  voltage: number | null
  fanSpeed: number | null
  defaultMode: number | null
}

export type BoxMode = 0 | 1 | 2
export type BoxLog = { time: string; message: string; level: 'info' | 'success' | 'error' }
