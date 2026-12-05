export function reorderProviders<T extends { priority: number }>(providers: T[], from: number, to: number): T[] {
  const reordered = [...providers]
  const [moved] = reordered.splice(from, 1)
  reordered.splice(to, 0, moved)
  return reordered.map((provider, priority) => ({ ...provider, priority }))
}
