import { configApi } from '@/services/config.service'
import { devicesApi } from '@/services/devices.service'
import { optionsApi } from '@/services/options.service'
import { proxyApi } from '@/services/proxy.service'
import { workFlowApi } from '@/services/workFlow.service'
import { linkQuotaApi } from '@/services/linkQuota.service'
import { configureStore } from '@reduxjs/toolkit'

export const store = configureStore({
  reducer: {
    [devicesApi.reducerPath]: devicesApi.reducer,
    [optionsApi.reducerPath]: optionsApi.reducer,
    [workFlowApi.reducerPath]: workFlowApi.reducer,
    [configApi.reducerPath]: configApi.reducer,
    [proxyApi.reducerPath]: proxyApi.reducer,
    [linkQuotaApi.reducerPath]: linkQuotaApi.reducer,
  },

  middleware: (getDefaultMiddleware) =>
    getDefaultMiddleware().concat(
      devicesApi.middleware,
      optionsApi.middleware,
      workFlowApi.middleware,
      configApi.middleware,
      proxyApi.middleware,
      linkQuotaApi.middleware,
    ),
})

export type RootState = ReturnType<typeof store.getState>
export type AppDispatch = typeof store.dispatch
