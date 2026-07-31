'use client'

import GradientButton from '@/components/GradientButton'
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
} from '@ant-design/icons'
import { Form, Skeleton, Tabs, message } from 'antd'
import { useEffect, useState, type ReactNode } from 'react'
import GmailConfigTab from './_components/GmailConfigTab'
import PhoneConfigTab from './_components/PhoneConfigTab'
import ProxyConfigTab from './_components/ProxyConfigTab'
import CodeConfigTab from './_components/CodeConfigTab'
import ScheduleConfigTab from './_components/ScheduleConfigTab'
import { createInitialProviderConfig, normalizeProviderConfig } from './providerConfig.factory'
import { notiError } from '@/utils/notiError'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'
import './provider-config.css'

const initialProviderConfig = createInitialProviderConfig()
type ProviderConfigPageTabKey = ProviderConfigTabKey | 'codes' | 'schedules'

type ConfigTabLabelProps = {
  icon: ReactNode
  label: string
  count: number
}

function ConfigTabLabel({ icon, label, count }: ConfigTabLabelProps) {
  return (
    <span className="config-tab-label inline-flex items-center gap-2.5">
      <span className="config-tab-icon flex h-8 w-8 shrink-0 items-center justify-center rounded-lg bg-blue-50 text-blue-600">
        {icon}
      </span>
      <span className="whitespace-nowrap font-semibold">{label}</span>
      <span className="config-tab-count inline-flex h-6 min-w-6 shrink-0 items-center justify-center rounded-full border border-blue-100 bg-white px-1.5 text-xs font-bold text-blue-600">
        {count}
      </span>
    </span>
  )
}

export default function ProviderConfigPage() {
  const [form] = Form.useForm<ProviderConfig>()

  const [activeTab, setActiveTab] = useState<ProviderConfigPageTabKey>('proxy')

  const { data: providerConfigResponse, isFetching } = useGetProviderConfigQuery()

  const [saveProviderConfig, { isLoading: isSaving }] = useSaveProviderConfigMutation()

  const proxyProviderCount = Form.useWatch((values) => values.proxy?.providers?.length ?? 0, form)
  const gmailProviderCount = Form.useWatch((values) => values.gmail?.providers?.length ?? 0, form)
  const phoneProviderCount = Form.useWatch((values) => values.phone?.providers?.length ?? 0, form)
  const codeConfigCount = Form.useWatch((values) => values.codeConfigs?.length ?? 0, form)
  const scheduleConfigCount = Form.useWatch((values) => values.scheduleConfigs?.length ?? 0, form)

  useEffect(() => {
    if (!providerConfigResponse) {
      return
    }

    form.setFieldsValue(normalizeProviderConfig(providerConfigResponse))
  }, [providerConfigResponse, form])

  const handleSave = async () => {
    try {
      await form.validateFields()
      const payload = form.getFieldsValue(true) as ProviderConfig
      const savedConfig = await saveProviderConfig(payload).unwrap()

      form.setFieldsValue(normalizeProviderConfig(savedConfig))

      message.success('Lưu cấu hình thành công')
    } catch (error: any) {
      if (isFormValidateError(error)) {
        const firstFieldName = error.errorFields[0]?.name?.[0]

        if (
          firstFieldName === 'proxy' ||
          firstFieldName === 'gmail' ||
          firstFieldName === 'phone' ||
          firstFieldName === 'codeConfigs' ||
          firstFieldName === 'scheduleConfigs'
        ) {
          setActiveTab(firstFieldName === 'codeConfigs' ? 'codes' : firstFieldName === 'scheduleConfigs' ? 'schedules' : firstFieldName)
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
            <GradientButton onClick={handleSave} disabled={isFetching || isSaving} icon={<SaveOutlined />}>
              {isSaving ? 'Đang lưu...' : 'Lưu cấu hình'}
            </GradientButton>
          }
        />

        {isFetching && !providerConfigResponse ? (
          <Skeleton active />
        ) : (
          <Tabs
            className="provider-config-tabs"
            activeKey={activeTab}
            onChange={(key) => setActiveTab(key as ProviderConfigPageTabKey)}
            items={[
              {
                key: 'proxy',
                forceRender: true,

                label: <ConfigTabLabel icon={<ApiOutlined />} label="Proxy" count={proxyProviderCount} />,

                children: <ProxyConfigTab />,
              },

              {
                key: 'gmail',
                forceRender: true,

                label: <ConfigTabLabel icon={<MailOutlined />} label="Gmail" count={gmailProviderCount} />,

                children: <GmailConfigTab />,
              },

              {
                key: 'phone',
                forceRender: true,

                label: <ConfigTabLabel icon={<MobileOutlined />} label="Điện thoại / OTP" count={phoneProviderCount} />,

                children: <PhoneConfigTab />,
              },
              {
                key: 'codes',
                forceRender: true,
                label: <ConfigTabLabel icon={<CodeOutlined />} label="Mã" count={codeConfigCount} />,
                children: <CodeConfigTab />,
              },
              {
                key: 'schedules',
                forceRender: true,
                label: <ConfigTabLabel icon={<OrderedListOutlined />} label="Cấu hình lượt" count={scheduleConfigCount} />,
                children: <ScheduleConfigTab />,
              },
            ]}
          />
        )}
      </div>
    </Form>
  )
}
