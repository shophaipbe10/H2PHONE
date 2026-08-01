export const formatCommaSeparatedValues = (value?: string | null): string => {
  return (value ?? '')
    .split(',')
    .map((item) => item.trim())
    .filter(Boolean)
    .join(', ')
}
