'use client'

import GradientButton from '@/components/GradientButton'
import Badge from '@/components/Badge'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import type { ProviderConfig, ProviderConfigTabKey, GmailProvider, PhoneProvider, ProxyProvider } from '@/types/providerConfig.type'
import { DeleteOutlined, PlusOutlined, SettingOutlined } from '@ant-design/icons'
import { Button, Card, Divider, Form, Input, Switch } from 'antd'
import { createProviderApiKey, createProviderByType } from '../../providerConfig.factory'
import type { ReactNode } from 'react'

type Provider = ProxyProvider | GmailProvider | PhoneProvider

type Props = {
  title: string
  description: string
  type: ProviderConfigTabKey
}

type ProviderFieldsProps = {
  type: ProviderConfigTabKey
  fieldName: number
  index: number
  onRemove: () => void
}

type RemoveListItem = (index: number | number[]) => void

export default function ProviderList({ title, description, type }: Props) {
  const handleRemoveProvider = (fieldName: number, remove: RemoveListItem) => {
    remove(fieldName)
  }

  return (
    <Card className="!rounded-3xl !border-[#AAD6FF] !bg-[var(--bg-card)] !shadow-[0px_4px_4px_0px_#ACC9FF99] [&_.ant-card-body]:!p-6">
      <Form.List name={[type, 'providers']}>
        {(fields, { add, remove }) => (
          <div className="flex flex-col gap-6">
            <div className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
              <div>
                <h3 className="m-0 text-base font-bold text-[var(--text-primary)]">{title}</h3>

                <div className="mt-2 text-sm text-[var(--text-tertiary)]">{description}</div>
              </div>

              <GradientButton htmlType="button" icon={<PlusOutlined />} onClick={() => add(createProviderByType(type, fields.length))}>
                Thêm provider
              </GradientButton>
            </div>

            {fields.length === 0 ? (
              <div className="rounded-2xl border border-dashed border-[var(--border-default)] p-8 text-center text-sm text-[var(--text-tertiary)]">
                Chưa có provider nào được cấu hình
              </div>
            ) : (
              <div className="flex flex-col gap-5">
                {fields.map((field, index) => (
                  <ProviderFields
                    key={field.key}
                    type={type}
                    fieldName={field.name}
                    index={index}
                    onRemove={() => handleRemoveProvider(field.name, remove)}
                  />
                ))}
              </div>
            )}
          </div>
        )}
      </Form.List>
    </Card>
  )
}

function ProviderFields({ type, fieldName, index, onRemove }: ProviderFieldsProps) {
  const form = Form.useFormInstance<ProviderConfig>()

  const provider = Form.useWatch([type, 'providers', fieldName], form) as Provider | undefined

  return (
    <div className="rounded-2xl border border-[#AAD6FF] bg-[var(--bg-card)] p-5 shadow-[0px_4px_4px_0px_#ACC9FF99]">
      <Form.Item name={[fieldName, 'id']} hidden>
        <Input />
      </Form.Item>

      <div className="flex flex-col gap-5">
        <div className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
          <div className="flex items-center gap-3">
            <Badge tone={provider?.enabled ? 'success' : 'default'}>{provider?.enabled ? 'Enabled' : 'Disabled'}</Badge>

            <span className="font-semibold text-[var(--text-primary)]">
              {provider?.name || `${type.toUpperCase()} Provider ${index + 1}`}
            </span>
          </div>

          <div className="flex items-center gap-2">
            <Form.Item name={[fieldName, 'enabled']} valuePropName="checked" className="!mb-0">
              <Switch />
            </Form.Item>

            <Button danger htmlType="button" icon={<DeleteOutlined />} className="!h-8 !w-8 !min-w-8 !p-0" onClick={onRemove} />
          </div>
        </div>

        <div className="flex flex-col gap-4">
          <ConfigSection title="Thông tin provider">
            <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-4">
              <FloatingField
                name={[fieldName, 'name']}
                watchName={[type, 'providers', fieldName, 'name']}
                label="Tên provider"
                required
                style={STYLES.DEFAULT}
              />

              {type !== 'proxy' && (
                <FloatingField
                  name={[fieldName, 'serviceCode']}
                  watchName={[type, 'providers', fieldName, 'serviceCode']}
                  label="Service code"
                  style={STYLES.DEFAULT}
                />
              )}

              <FloatingField
                name={[fieldName, 'priority']}
                label="Priority"
                type="number"
                required
                style={STYLES.DEFAULT}
                config={{ number: { min: 0 } }}
                watchName={[type, 'providers', fieldName, 'priority']}
              />
            </div>
          </ConfigSection>

          {type === 'proxy' ? <ProviderApiKeys type={type} fieldName={fieldName} /> : <SingleProviderApiKey type={type} fieldName={fieldName} />}

          {type === 'proxy' && <ProxyProviderFields fieldName={fieldName} />}

          {type === 'gmail' && <GmailProviderFields fieldName={fieldName} />}

          {type === 'phone' && <PhoneProviderFields fieldName={fieldName} />}

          <ConfigSection title="Điều kiện chuyển provider">
            <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
              <Form.Item
                name={[fieldName, 'switchProviderWhenFailed']}
                label={<Label text="Đổi provider khi hết số lần retry" />}
                valuePropName="checked"
              >
                <Switch />
              </Form.Item>
            </div>
          </ConfigSection>
        </div>

        <Divider className="!m-0" />

        <div className="flex items-center gap-2 text-xs text-[var(--text-tertiary)]">
          <SettingOutlined />

          <span>
            {type === 'proxy' ? (
              <>Có thể dùng biến trong URL: {'{{apiKey}}'}, {'{{deviceId}}'}.</>
            ) : (
              <>
                Có thể dùng biến trong URL: {'{{apiKey}}'}, {'{{serviceCode}}'}, {'{{deviceId}}'}, {'{{requestId}}'}, {'{{account}}'}, {'{{otp}}'}.
              </>
            )}
          </span>
        </div>
      </div>
    </div>
  )
}

function ProviderApiKeys({ type, fieldName }: { type: ProviderConfigTabKey; fieldName: number }) {
  const handleRemoveKey = (keyFieldName: number, remove: RemoveListItem) => {
    remove(keyFieldName)
  }

  return (
    <ConfigSection title="API keys">
      <Form.List name={[fieldName, 'apiKeys']}>
        {(fields, { add, remove }) => (
          <div className="flex flex-col gap-4">
            {fields.map((field, index) => (
              <div key={field.key} className="grid grid-cols-1 gap-4 rounded-xl border border-[#AAD6FF] bg-slate-50/60 p-4 md:grid-cols-[1fr_1.4fr_32px]">
                <Form.Item name={[field.name, 'id']} hidden>
                  <Input />
                </Form.Item>

                <FloatingField
                  name={[field.name, 'name']}
                  watchName={[type, 'providers', fieldName, 'apiKeys', field.name, 'name']}
                  label={`Tên key ${index + 1}`}
                  required
                  style={STYLES.DEFAULT}
                />

                <FloatingField
                  name={[field.name, 'apiKey']}
                  watchName={[type, 'providers', fieldName, 'apiKeys', field.name, 'apiKey']}
                  label="API Key"
                  type="password"
                  required
                  style={STYLES.DEFAULT}
                />

                <Button
                  danger
                  htmlType="button"
                  icon={<DeleteOutlined />}
                  className="!h-8 !w-8 !min-w-8 !p-0"
                  disabled={fields.length === 1}
                  onClick={() => handleRemoveKey(field.name, remove)}
                />
              </div>
            ))}

            <GradientButton htmlType="button" variant="secondary" icon={<PlusOutlined />} onClick={() => add(createProviderApiKey(`Key ${fields.length + 1}`))}>
              Thêm key
            </GradientButton>
          </div>
        )}
      </Form.List>
    </ConfigSection>
  )
}

function SingleProviderApiKey({ type, fieldName }: { type: ProviderConfigTabKey; fieldName: number }) {
  return (
    <ConfigSection title="API key">
      <FloatingField
        name={[fieldName, 'apiKey']}
        watchName={[type, 'providers', fieldName, 'apiKey']}
        label="API Key"
        type="password"
        required
        style={STYLES.DEFAULT}
      />
    </ConfigSection>
  )
}

function ProxyProviderFields({ fieldName }: { fieldName: number }) {
  return (
    <>
      <ConfigSection title="API Proxy">
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
          <FloatingField
            name={[fieldName, 'getProxyUrl']}
            watchName={['proxy', 'providers', fieldName, 'getProxyUrl']}
            label="API lấy proxy"
            required
            style={STYLES.DEFAULT}
          />

          <FloatingField
            name={[fieldName, 'proxyResponsePath']}
            watchName={['proxy', 'providers', fieldName, 'proxyResponsePath']}
            label="Proxy response path"
            style={STYLES.DEFAULT}
          />
        </div>
      </ConfigSection>

      <RetryFields
        providerType="proxy"
        fieldName={fieldName}
        retryName="getProxyRetryPerProvider"
        retryLabel="Retry lấy proxy"
        delayName="getProxyDelaySeconds"
        delayLabel="Delay lấy proxy seconds"
      />
    </>
  )
}

function GmailProviderFields({ fieldName }: { fieldName: number }) {
  return (
    <>
      <ConfigSection title="API tài khoản Gmail">
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
          <FloatingField
            name={[fieldName, 'getAccountUrl']}
            watchName={['gmail', 'providers', fieldName, 'getAccountUrl']}
            label="API lấy Gmail/account"
            required
            style={STYLES.DEFAULT}
          />

          <FloatingField
            name={[fieldName, 'accountResponsePath']}
            watchName={['gmail', 'providers', fieldName, 'accountResponsePath']}
            label="Email response path"
            style={STYLES.DEFAULT}
          />
        </div>
      </ConfigSection>

      <ConfigSection title="API OTP Gmail">
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-3">
          <FloatingField
            name={[fieldName, 'getOtpUrl']}
            watchName={['gmail', 'providers', fieldName, 'getOtpUrl']}
            label="API lấy OTP / code Gmail"
            required
            style={STYLES.DEFAULT}
          />

          <FloatingField
            name={[fieldName, 'requestIdResponsePath']}
            watchName={['gmail', 'providers', fieldName, 'requestIdResponsePath']}
            label="Request ID path"
            style={STYLES.DEFAULT}
          />

          <FloatingField
            name={[fieldName, 'otpResponsePath']}
            watchName={['gmail', 'providers', fieldName, 'otpResponsePath']}
            label="OTP response path"
            style={STYLES.DEFAULT}
          />
        </div>
      </ConfigSection>

      <RetryFields
        providerType="gmail"
        fieldName={fieldName}
        retryName="getAccountRetryPerProvider"
        retryLabel="Retry lấy Gmail/account"
        delayName="getAccountDelaySeconds"
        delayLabel="Delay lấy Gmail seconds"
      />

      <RetryFields
        providerType="gmail"
        fieldName={fieldName}
        retryName="getOtpRetryPerProvider"
        retryLabel="Retry lấy OTP"
        delayName="getOtpDelaySeconds"
        delayLabel="Delay lấy OTP seconds"
      />
    </>
  )
}

function PhoneProviderFields({ fieldName }: { fieldName: number }) {
  return (
    <>
      <ConfigSection title="API số điện thoại">
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
          <FloatingField
            name={[fieldName, 'getPhoneUrl']}
            watchName={['phone', 'providers', fieldName, 'getPhoneUrl']}
            label="API lấy số điện thoại"
            required
            style={STYLES.DEFAULT}
          />

          <FloatingField
            name={[fieldName, 'phoneResponsePath']}
            watchName={['phone', 'providers', fieldName, 'phoneResponsePath']}
            label="Phone response path"
            style={STYLES.DEFAULT}
          />
        </div>
      </ConfigSection>

      <ConfigSection title="API OTP / SMS">
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-3">
          <FloatingField
            name={[fieldName, 'getOtpUrl']}
            watchName={['phone', 'providers', fieldName, 'getOtpUrl']}
            label="API lấy OTP / code SMS"
            required
            style={STYLES.DEFAULT}
          />

          <FloatingField
            name={[fieldName, 'requestIdResponsePath']}
            watchName={['phone', 'providers', fieldName, 'requestIdResponsePath']}
            label="Request ID path"
            style={STYLES.DEFAULT}
          />

          <FloatingField
            name={[fieldName, 'otpResponsePath']}
            watchName={['phone', 'providers', fieldName, 'otpResponsePath']}
            label="OTP response path"
            style={STYLES.DEFAULT}
          />
        </div>
      </ConfigSection>

      <RetryFields
        providerType="phone"
        fieldName={fieldName}
        retryName="getPhoneRetryPerProvider"
        retryLabel="Retry lấy số"
        delayName="getPhoneDelaySeconds"
        delayLabel="Delay lấy số seconds"
      />

      <RetryFields
        providerType="phone"
        fieldName={fieldName}
        retryName="getOtpRetryPerProvider"
        retryLabel="Retry lấy OTP"
        delayName="getOtpDelaySeconds"
        delayLabel="Delay lấy OTP seconds"
      />
    </>
  )
}

type RetryFieldsProps = {
  providerType: ProviderConfigTabKey
  fieldName: number
  retryName: string
  retryLabel: string
  delayName: string
  delayLabel: string
}

function RetryFields({ providerType, fieldName, retryName, retryLabel, delayName, delayLabel }: RetryFieldsProps) {
  return (
    <ConfigSection title="Retry và thời gian chờ">
      <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
        <FloatingField
          name={[fieldName, retryName]}
          label={retryLabel}
          type="number"
          required
          style={STYLES.DEFAULT}
          config={{ number: { min: 1 } }}
          watchName={[providerType, 'providers', fieldName, retryName]}
        />

        <FloatingField
          name={[fieldName, delayName]}
          label={delayLabel}
          type="number"
          required
          style={STYLES.DEFAULT}
          config={{ number: { min: 0 } }}
          watchName={[providerType, 'providers', fieldName, delayName]}
        />
      </div>
    </ConfigSection>
  )
}

function ConfigSection({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="flex flex-col gap-4 rounded-xl border border-[#AAD6FF] bg-white p-4">
      <div className="text-sm font-bold text-[var(--text-primary)]">{title}</div>
      {children}
    </section>
  )
}

function Label({ text }: { text: string }) {
  return <span className="font-semibold text-[var(--text-primary)]">{text}</span>
}
