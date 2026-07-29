'use client'

import GradientButton from '@/components/GradientButton'
import Badge from '@/components/Badge'
import { useGetProviderConfigQuery, useSaveProviderConfigMutation } from '@/services/providerConfig.service'
import type { ProviderConfig, ProviderConfigTabKey } from '@/types/providerConfig.type'
import { ApiOutlined, LinkOutlined, MailOutlined, MobileOutlined, OrderedListOutlined, SaveOutlined, SettingOutlined } from '@ant-design/icons'
import { Form, Skeleton, Tabs, message } from 'antd'
import { useEffect, useState } from 'react'
import GmailConfigTab from './_components/GmailConfigTab'
import PhoneConfigTab from './_components/PhoneConfigTab'
import ProxyConfigTab from './_components/ProxyConfigTab'
import LinkConfigTab from './_components/LinkConfigTab'
import ScheduleConfigTab from './_components/ScheduleConfigTab'
import { createInitialProviderConfig, normalizeProviderConfig } from './providerConfig.factory'
import { notiError } from '@/utils/notiError'
import { isFormValidateError, scrollToFirstError } from '@/utils/formScrollToError'

const initialProviderConfig = createInitialProviderConfig()
type ProviderConfigPageTabKey = ProviderConfigTabKey | 'links' | 'schedules'

export default function ProviderConfigPage() {
  const [form] = Form.useForm<ProviderConfig>()

  const [activeTab, setActiveTab] = useState<ProviderConfigPageTabKey>('proxy')

  const { data: providerConfigResponse, isFetching, isError, error } = useGetProviderConfigQuery()

  const [saveProviderConfig, { isLoading: isSaving }] = useSaveProviderConfigMutation()

  const proxyProviders = Form.useWatch(['proxy', 'providers'], form) ?? []

  const gmailProviders = Form.useWatch(['gmail', 'providers'], form) ?? []

  const phoneProviders = Form.useWatch(['phone', 'providers'], form) ?? []
  const linkConfigs = Form.useWatch('linkConfigs', form) ?? []
  const scheduleConfigs = Form.useWatch('scheduleConfigs', form) ?? []

  useEffect(() => {
    if (!providerConfigResponse) {
      return
    }

    form.setFieldsValue(normalizeProviderConfig(providerConfigResponse))
  }, [providerConfigResponse, form])

  useEffect(() => {
    if (!isError) {
      return
    }

    notiError(error, 'Không tải được cấu hình')
  }, [isError, error])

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

        if (firstFieldName === 'proxy' || firstFieldName === 'gmail' || firstFieldName === 'phone' || firstFieldName === 'linkConfigs' || firstFieldName === 'scheduleConfigs') {
          setActiveTab(firstFieldName === 'linkConfigs' ? 'links' : firstFieldName === 'scheduleConfigs' ? 'schedules' : firstFieldName)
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
        <div className="rounded-3xl border border-[#AAD6FF] bg-[linear-gradient(135deg,var(--theme-gradient-from),var(--theme-gradient-to)),var(--bg-card)] p-5 shadow-[0px_4px_4px_0px_#ACC9FF99]">
          <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
            <div className="flex items-center gap-3">
              <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-[linear-gradient(135deg,var(--theme-primary),var(--theme-accent))] text-white shadow-[0_0_24px_rgba(42,170,125,0.3)]">
                <SettingOutlined />
              </div>

              <div>
                <h2 className="m-0 text-xl font-bold text-[var(--text-primary)]">Cấu hình hệ thống</h2>

                <div className="mt-1 text-sm text-[var(--text-tertiary)]">Quản lý provider, bộ code và mẫu lượt dùng trong workflow.</div>
              </div>
            </div>

            <GradientButton onClick={handleSave} disabled={isFetching || isSaving} icon={<SaveOutlined />}>
              {isSaving ? 'Đang lưu...' : 'Lưu cấu hình'}
            </GradientButton>
          </div>
        </div>

        {isFetching && !providerConfigResponse ? (
          <Skeleton active />
        ) : (
          <Tabs
            className="
              [&_.ant-tabs-nav]:!mb-6
              [&_.ant-tabs-nav:before]:!border-[var(--border-default)]
              [&_.ant-tabs-nav-list]:!gap-8
              [&_.ant-tabs-tab]:!px-0
              [&_.ant-tabs-tab]:!py-3
              [&_.ant-tabs-tab]:!text-[var(--text-primary)]
              [&_.ant-tabs-tab]:!opacity-85
              [&_.ant-tabs-tab:hover]:!text-[var(--theme-primary)]
              [&_.ant-tabs-tab:hover]:!opacity-100
              [&_.ant-tabs-tab-btn]:!text-inherit
              [&_.ant-tabs-tab-active]:!opacity-100
              [&_.ant-tabs-tab-active_.ant-tabs-tab-btn]:!text-[var(--theme-primary)]
              [&_.ant-tabs-ink-bar]:!bg-[var(--theme-primary)]
            "
            activeKey={activeTab}
            onChange={(key) => setActiveTab(key as ProviderConfigPageTabKey)}
            items={[
              {
                key: 'proxy',
                forceRender: true,

                label: (
                  <span className="inline-flex items-center gap-2">
                    <ApiOutlined />

                    <span>Proxy</span>

                    <Badge>{proxyProviders.length}</Badge>
                  </span>
                ),

                children: <ProxyConfigTab />,
              },

              {
                key: 'gmail',
                forceRender: true,

                label: (
                  <span className="inline-flex items-center gap-2">
                    <MailOutlined />

                    <span>Gmail</span>

                    <Badge>{gmailProviders.length}</Badge>
                  </span>
                ),

                children: <GmailConfigTab />,
              },

              {
                key: 'phone',
                forceRender: true,

                label: (
                  <span className="inline-flex items-center gap-2">
                    <MobileOutlined />

                    <span>Phone / OTP</span>

                    <Badge>{phoneProviders.length}</Badge>
                  </span>
                ),

                children: <PhoneConfigTab />,
              },
              {
                key: 'links',
                forceRender: true,
                label: <span className="inline-flex items-center gap-2"><LinkOutlined /><span>Code</span><Badge tone="blue">{linkConfigs.length}</Badge></span>,
                children: <LinkConfigTab />,
              },
              {
                key: 'schedules',
                forceRender: true,
                label: <span className="inline-flex items-center gap-2"><OrderedListOutlined /><span>Cấu hình lượt</span><Badge tone="blue">{scheduleConfigs.length}</Badge></span>,
                children: <ScheduleConfigTab />,
              },
            ]}
          />
        )}
      </div>
    </Form>
  )
}
