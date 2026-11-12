import assert from 'node:assert/strict'
import { test } from 'node:test'
import { reorderProviders } from './reorderProviders.ts'

test('moving an active provider updates the saved priority order', () => {
  const providers = [
    { name: 'VeryOTP', enabled: true, priority: 0 },
    { name: '365OTP', enabled: true, priority: 1 },
  ]

  const reordered = reorderProviders(providers, 1, 0)

  assert.deepEqual(reordered.map(({ name, priority }) => ({ name, priority })), [
    { name: '365OTP', priority: 0 },
    { name: 'VeryOTP', priority: 1 },
  ])
  assert.deepEqual(providers.map(({ priority }) => priority), [0, 1])
})
