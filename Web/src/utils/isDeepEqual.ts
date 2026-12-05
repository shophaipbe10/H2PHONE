export const isDeepEqual = (left: unknown, right: unknown) => {
  if (left === right) return true

  try {
    return JSON.stringify(left) === JSON.stringify(right)
  } catch {
    return false
  }
}
