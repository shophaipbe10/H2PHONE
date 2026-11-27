'use client'

import ActionButton from '@/components/ActionButton'
import NavigationTabs from '@/components/NavigationTabs'
import PageSectionHeader from '@/components/PageSectionHeader'
import { useGetProviderConfigQuery, useSaveProviderConfigMutation } from '@/services/providerConfig.service'
import type { ProviderConfig, ProviderConfigTabKey } from '@/types/providerConfig.type'
import {
  ApiOutlined,
  CodeOutlined,
  MailOutlined,
  MobileOutlined,
  OrderedListOutlined,
  SaveOutlined,
  SettingOutlined,
  WifiOutlined,
} from '@ant-design/icons'
import { Form, message } from 'antd'
import { useCallback, useRef, useState } from 'react'
import GmailConfigTab from './_components/GmailConfigTab'
import PhoneConfigTab from './_components/PhoneConfigTab'
import ProxyConfigTab from './_components/ProxyConfigTab'
import CodeConfigTab from './_components/CodeConfigTab'
import ScheduleConfigTab from './_components/ScheduleConfigTab'
import ModemConfigTab from './_components/ModemConfigTab'
import FallbackCodeTab from './_components/FallbackCodeTab'
import IpLookupConfigTab from './_components/IpLookupConfigTab'
import { createInitialProviderConfig, normalizeProviderConfig } from './providerConfig.factory'
import { notiError } from '@/utils/notiError'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'
import './provider-config.css'
import { useDeferredRenderValue } from '@/hooks/useDeferredRenderValue'
import PageSkeleton from '@/components/PageSkeleton'
import { isDeepEqual } from '@/utils/isDeepEqual'
import { formatProviderRequestJson } from '@/utils/providerRequestJson'

const initialProviderConfig = createInitialProviderConfig()
type ProviderConfigPageTabKey = ProviderConfigTabKey | 'codes' | 'schedules' | 'modem' | 'fallback' | 'ipLookup'

export default function ProviderConfigPage() {
  const [form] = Form.useForm<ProviderConfig>()
  const reorderedTypes = useRef(new Set<ProviderConfigTabKey>())
  const markReordered = useCallback((type: ProviderConfigTabKey) => {
    reorderedTypes.current.add(type)
  }, [])

  const [activeTab, setActiveTab] = useState<ProviderConfigPageTabKey>('proxy')

  const { data: providerConfigResponse, isFetching } = useGetProviderConfigQuery()

  const [saveProviderConfig, { isLoading: isSaving }] = useSaveProviderConfigMutation()

  const watchOptions = { form, preserve: true }
  const proxyProviderCount = Form.useWatch((values) => values.proxy?.providers?.length ?? 0, watchOptions)
  const gmailProviderCount = Form.useWatch((values) => values.gmail?.providers?.length ?? 0, watchOptions)
  const phoneProviderCount = Form.useWatch((values) => values.phone?.providers?.length ?? 0, watchOptions)
  const ipLookupProviderCount = Form.useWatch((values) => values.ipLookup?.providers?.length ?? 0, watchOptions)
  const codeConfigCount = Form.useWatch((values) => values.codeConfigs?.length ?? 0, watchOptions)
  const fallbackCount = Form.useWatch((values) => values.fallbacks?.length ?? 0, watchOptions)
  const scheduleConfigCount = Form.useWatch((values) => values.scheduleConfigs?.length ?? 0, watchOptions)

  const prepareProviderConfig = useCallback(
    (response: ProviderConfig) => {
      const normalizedConfig = normalizeProviderConfig(response)
      if (!isDeepEqual(form.getFieldsValue(true), normalizedConfig)) {
        form.setFieldsValue(normalizedConfig)
      }
    },
    [form],
  )
  const preparedProviderConfig = useDeferredRenderValue(providerConfigResponse, prepareProviderConfig)
  const formReady = Boolean(preparedProviderConfig)

  const handleSave = async () => {
    try {
      await form.validateFields()
      const payload = formatProviderRequestJson(normalizeProviderConfig(form.getFieldsValue(true) as ProviderConfig))
      payload.ipLookup.providers = payload.ipLookup.providers.map((provider, priority) => ({ ...provider, priority }))
      for (const type of reorderedTypes.current) {
        if (type === 'phone') payload.phone.providers = payload.phone.providers.map((provider, priority) => ({ ...provider, priority }))
        if (type === 'gmail') payload.gmail.providers = payload.gmail.providers.map((provider, priority) => ({ ...provider, priority }))
        if (type === 'proxy') payload.proxy.providers = payload.proxy.providers.map((provider, priority) => ({ ...provider, priority }))
      }
      form.setFieldsValue(payload)
      const savedConfig = await saveProviderConfig(payload).unwrap()

      for (const type of reorderedTypes.current) {
        const requested = payload[type].providers.map((provider) => `${provider.name}:${provider.priority}`)
        const saved = savedConfig[type].providers.map((provider) => `${provider.name}:${provider.priority}`)
        if (!isDeepEqual(requested, saved)) {
          throw new Error('Server chưa lưu đúng thứ tự nhà cung cấp. Vui lòng thử lại.')
        }
      }

      form.setFieldsValue(normalizeProviderConfig(savedConfig))
      reorderedTypes.current.clear()

      message.success('Lưu cấu hình thành công')
    } catch (error: any) {
      if (isFormValidateError(error)) {
        const firstFieldName = error.errorFields[0]?.name?.[0]

        if (
          firstFieldName === 'proxy' ||
          firstFieldName === 'gmail' ||
          firstFieldName === 'phone' ||
          firstFieldName === 'modem' ||
          firstFieldName === 'ipLookup' ||
          firstFieldName === 'fallbacks' ||
          firstFieldName === 'codeConfigs' ||
          firstFieldName === 'scheduleConfigs'
        ) {
          setActiveTab(firstFieldName === 'codeConfigs' ? 'codes' : firstFieldName === 'scheduleConfigs' ? 'schedules' : firstFieldName === 'fallbacks' ? 'fallback' : firstFieldName)
        }

        scrollToFirstError({ error, form })
        message.warning('Vui lòng kiểm tra lại các trường bắt buộc')
        return
      }

      notiError(error)
    }
  }

  return (
    <Form<ProviderConfig> form={form} layout="vertical" initialValues={initialProviderConfig}>
      <div className="flex flex-col gap-6">
        <PageSectionHeader
          icon={<SettingOutlined />}
          title="Cấu hình hệ thống"
          description="Quản lý nhà cung cấp, bộ mã và mẫu lượt dùng trong luồng chạy."
          actions={
            <ActionButton onClick={handleSave} disabled={isFetching || isSaving} icon={<SaveOutlined />}>
              {isSaving ? 'Đang lưu...' : 'Lưu cấu hình'}
            </ActionButton>
          }
        />

        {!formReady || (isFetching && !providerConfigResponse) ? (
          <PageSkeleton />
        ) : (
          <NavigationTabs
            activeKey={activeTab}
            onChange={(key) => setActiveTab(key as ProviderConfigPageTabKey)}
            items={[
              {
                key: 'proxy',
                label: 'Proxy',
                icon: <ApiOutlined />,
                count: proxyProviderCount,

                children: <ProxyConfigTab onReorder={markReordered} />,
              },

              {
                key: 'gmail',
                label: 'Gmail',
                icon: <MailOutlined />,
                count: gmailProviderCount,

                children: <GmailConfigTab onReorder={markReordered} />,
              },

              {
                key: 'phone',
                label: 'Điện thoại / OTP',
                icon: <MobileOutlined />,
                count: phoneProviderCount,

                children: <PhoneConfigTab onReorder={markReordered} />,
              },
              { key: 'ipLookup', label: 'Kiểm tra IP', icon: <ApiOutlined />, count: ipLookupProviderCount, children: <IpLookupConfigTab /> },
              {
                key: 'codes',
                label: 'Mã',
                icon: <CodeOutlined />,
                count: codeConfigCount,
                children: <CodeConfigTab />,
              },
              {
                key: 'fallback',
                label: 'Fallback',
                icon: <CodeOutlined />,
                count: fallbackCount,
                children: <FallbackCodeTab />,
              },
              {
                key: 'schedules',
                label: 'Cấu hình lượt',
                icon: <OrderedListOutlined />,
                count: scheduleConfigCount,
                children: <ScheduleConfigTab />,
              },
              {
                key: 'modem',
                label: 'Cấu hình modem WF',
                icon: <WifiOutlined />,
                children: <ModemConfigTab />,
              },
            ]}
          />
        )}
      </div>
    </Form>
  )
}
