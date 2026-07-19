import dayjs, { Dayjs } from 'dayjs'

export type DateFormatType =
  | 'iso-start' // 2024-02-10T00:00:00.000Z
  | 'iso-end' // 2024-02-10T23:59:59.999Z
  | 'ymd-dash' // 2024-02-10
  | 'ymd' // 2024/02/10
  | 'dmy' // 10/02/2024
  | 'dmy-dash' // 10-02-2024
  | 'date-time' // 10/02/2024 14:30
  | 'iso' // Giữ nguyên giờ, chỉ toISOString // '2024-03-30T17:00:00.000Z'

export const formatDate = (
  date: string | Date | Dayjs | null | undefined,
  type: DateFormatType = 'iso'
): string | undefined => {
  if (!date) return undefined

  const d = dayjs(date)

  if (!d.isValid()) return undefined

  switch (type) {
    case 'iso-start':
      return d.startOf('day').toISOString()

    case 'iso-end':
      return d.endOf('day').toISOString()

    case 'ymd-dash':
      return d.format('YYYY-MM-DD')
    case 'ymd':
      return d.format('YYYY/MM/DD')

    case 'dmy':
      return d.format('DD/MM/YYYY')

    case 'dmy-dash':
      return d.format('DD-MM-YYYY')

    case 'date-time':
      return d.format('DD/MM/YYYY HH:mm')

    // Định dạng 2024-03-30T17:00:00.000Z gửi xuống backend
    case 'iso':
    default:
      return d.toISOString()
  }
}
