export type LinkQuotaSavedData = {
  data: string
  account: string
  password: string
  deviceId: string
  saveMode: 'auto' | 'manual'
  createdAt: string
  activityCount: number
  activityDates: Record<string, number>
}

export type LinkQuotaStatistics = {
  url: string
  tag?: string
  target: number
  completed: number
  reserved: number
  remaining: number
  savedData: LinkQuotaSavedData[]
}

export type LinkQuotaDailyStatistics = {
  date: string
  runType: 'reg' | 'no_reg'
  totalLinks: number
  totalTarget: number
  totalCompleted: number
  totalReserved: number
  totalRemaining: number
  links: LinkQuotaStatistics[]
}
