import type { ReactNode } from 'react'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import type { ProviderConfigTabKey } from '@/types/providerConfig.type'
import { Form, Switch } from 'antd'

type ProviderFieldProps = {
  fieldName: number
}

export const HTTP_METHOD_OPTIONS = ['GET', 'POST', 'PUT', 'PATCH', 'DELETE'].map((value) => ({ label: value, value }))

const BALANCE_CURRENCY_OPTIONS = [
  { label: 'VND (₫)', value: 'VND' },
  { label: 'USD ($)', value: 'USD' },
]

type RetryFieldsProps = ProviderFieldProps & {
  providerType: ProviderConfigTabKey
  retryName: string
  retryLabel: string
  delayName: string
  delayLabel: string
}

export function ProxyProviderFields({ fieldName }: ProviderFieldProps) {
  return (
    <>
      <ConfigSection title="API Proxy">
        <div className="grid grid-cols-1 gap-4 md:grid-cols-[140px_1fr_1fr]">
          <FloatingField name={[fieldName, 'getProxyMethod']} watchName={['proxy', 'providers', fieldName, 'getProxyMethod']} label="Method" type="select" options={HTTP_METHOD_OPTIONS} required style={STYLES.DEFAULT} />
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
        <RequestExtraFields providerType="proxy" fieldName={fieldName} prefix="getProxy" />
      </ConfigSection>

      <RetryFields
        providerType="proxy"
        fieldName={fieldName}
        retryName="getProxyRetryPerProvider"
        retryLabel="Retry lấy proxy"
        delayName="getProxyDelaySeconds"
        delayLabel="Delay lấy proxy seconds"
      />
      <SwitchConditionFields providerType="proxy" fieldName={fieldName} description="API lấy proxy" />
    </>
  )
}

export function GmailProviderFields({ fieldName }: ProviderFieldProps) {
  return (
    <>
      <ConfigSection title="API tài khoản Gmail">
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-[140px_1fr_1fr_1fr]">
          <FloatingField name={[fieldName, 'getAccountMethod']} watchName={['gmail', 'providers', fieldName, 'getAccountMethod']} label="Method" type="select" options={HTTP_METHOD_OPTIONS} required style={STYLES.DEFAULT} />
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
          <FloatingField
            name={[fieldName, 'getAccountRequestIdResponsePath']}
            watchName={['gmail', 'providers', fieldName, 'getAccountRequestIdResponsePath']}
            label="Request ID path"
            style={STYLES.DEFAULT}
          />
        </div>
        <RequestExtraFields providerType="gmail" fieldName={fieldName} prefix="getAccount" />
      </ConfigSection>

      <ConfigSection title="API OTP Gmail">
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-[140px_1fr_1fr]">
          <FloatingField name={[fieldName, 'getOtpMethod']} watchName={['gmail', 'providers', fieldName, 'getOtpMethod']} label="Method" type="select" options={HTTP_METHOD_OPTIONS} required style={STYLES.DEFAULT} />
          <FloatingField
            name={[fieldName, 'getOtpUrl']}
            watchName={['gmail', 'providers', fieldName, 'getOtpUrl']}
            label="API lấy OTP / code Gmail"
            required
            style={STYLES.DEFAULT}
          />
          <FloatingField
            name={[fieldName, 'otpResponsePath']}
            watchName={['gmail', 'providers', fieldName, 'otpResponsePath']}
            label="OTP response path"
            style={STYLES.DEFAULT}
          />
        </div>
        <RequestExtraFields providerType="gmail" fieldName={fieldName} prefix="getOtp" />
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
      <SwitchConditionFields providerType="gmail" fieldName={fieldName} description="API lấy Gmail/account hoặc OTP" />
    </>
  )
}

export function PhoneProviderFields({ fieldName }: ProviderFieldProps) {
  return (
    <>
      <ConfigSection title="API số điện thoại">
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-[140px_1fr_1fr_1fr]">
          <FloatingField name={[fieldName, 'getPhoneMethod']} watchName={['phone', 'providers', fieldName, 'getPhoneMethod']} label="Method" type="select" options={HTTP_METHOD_OPTIONS} required style={STYLES.DEFAULT} />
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
          <FloatingField
            name={[fieldName, 'getPhoneRequestIdResponsePath']}
            watchName={['phone', 'providers', fieldName, 'getPhoneRequestIdResponsePath']}
            label="Request ID path"
            style={STYLES.DEFAULT}
          />
        </div>
        <RequestExtraFields providerType="phone" fieldName={fieldName} prefix="getPhone" />
      </ConfigSection>

      <ConfigSection title="API OTP / SMS">
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-[140px_1fr_1fr]">
          <FloatingField name={[fieldName, 'getOtpMethod']} watchName={['phone', 'providers', fieldName, 'getOtpMethod']} label="Method" type="select" options={HTTP_METHOD_OPTIONS} required style={STYLES.DEFAULT} />
          <FloatingField
            name={[fieldName, 'getOtpUrl']}
            watchName={['phone', 'providers', fieldName, 'getOtpUrl']}
            label="API lấy OTP / code SMS"
            required
            style={STYLES.DEFAULT}
          />
          <FloatingField
            name={[fieldName, 'otpResponsePath']}
            watchName={['phone', 'providers', fieldName, 'otpResponsePath']}
            label="OTP response path"
            style={STYLES.DEFAULT}
          />
        </div>
        <RequestExtraFields providerType="phone" fieldName={fieldName} prefix="getOtp" />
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
      <SwitchConditionFields providerType="phone" fieldName={fieldName} description="API lấy số hoặc OTP" />
    </>
  )
}

export function ProviderGetMeFields({ providerType, fieldName }: ProviderFieldProps & { providerType: ProviderConfigTabKey }) {
  const balanceEnabled = Form.useWatch([providerType, 'providers', fieldName, 'balanceEnabled'])

  return (
    <ConfigSection title="API kiểm tra số dư">
      <Form.Item
        name={[fieldName, 'balanceEnabled']}
        label={<span className="font-semibold text-[var(--text-primary)]">Hiển thị số dư trên Sidebar</span>}
        valuePropName="checked"
        className="!mb-0"
      >
        <Switch />
      </Form.Item>

      {balanceEnabled && (
        <div className="flex flex-col gap-4">
          <div className="grid grid-cols-1 gap-4 lg:grid-cols-[140px_1fr_1fr_160px]">
            <FloatingField
              name={[fieldName, 'getBalanceMethod']}
              watchName={[providerType, 'providers', fieldName, 'getBalanceMethod']}
              label="Method"
              type="select"
              options={HTTP_METHOD_OPTIONS}
              required
              style={STYLES.DEFAULT}
            />
            <FloatingField
              name={[fieldName, 'getBalanceUrl']}
              watchName={[providerType, 'providers', fieldName, 'getBalanceUrl']}
              label="API số dư"
              required
              style={STYLES.DEFAULT}
            />
            <FloatingField
              name={[fieldName, 'balanceResponsePath']}
              watchName={[providerType, 'providers', fieldName, 'balanceResponsePath']}
              label="Balance response path"
              style={STYLES.DEFAULT}
            />
            <FloatingField
              name={[fieldName, 'balanceCurrency']}
              watchName={[providerType, 'providers', fieldName, 'balanceCurrency']}
              label="Đơn vị tiền"
              type="select"
              options={BALANCE_CURRENCY_OPTIONS}
              required
              style={STYLES.DEFAULT}
            />
          </div>

          <RequestExtraFields providerType={providerType} fieldName={fieldName} prefix="getBalance" />

        </div>
      )}
    </ConfigSection>
  )
}

function RequestExtraFields({ providerType, fieldName, prefix }: ProviderFieldProps & { providerType: ProviderConfigTabKey; prefix: string }) {
  return (
    <div className="mt-4 grid grid-cols-1 gap-4">
      <FloatingField
        name={[fieldName, `${prefix}BearerToken`]}
        watchName={[providerType, 'providers', fieldName, `${prefix}BearerToken`]}
        label="Bearer token"
        type="password"
        style={STYLES.DEFAULT}
      />
      <FloatingField
        name={[fieldName, `${prefix}Headers`]}
        watchName={[providerType, 'providers', fieldName, `${prefix}Headers`]}
        label='Headers JSON, vd: {"X-API-Key":"{{apiKey}}"}'
        type="textarea"
        tabFillValue='{"X-API-Key":"{{apiKey}}"}'
        style={STYLES.DEFAULT}
      />
      <div>
        <FloatingField
          name={[fieldName, `${prefix}Body`]}
          watchName={[providerType, 'providers', fieldName, `${prefix}Body`]}
          label='Body JSON/text, vd: {"service":"{{serviceCode}}"}'
          type="textarea"
          tabFillValue='{"service":"{{serviceCode}}"}'
          style={STYLES.DEFAULT}
        />
      </div>
    </div>
  )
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

function SwitchConditionFields({ providerType, fieldName, description }: ProviderFieldProps & { providerType: ProviderConfigTabKey; description: string }) {
  return (
    <ConfigSection title={`Điều kiện đổi Provider ${providerType === 'proxy' ? 'Proxy' : providerType === 'gmail' ? 'Gmail' : 'Điện thoại / OTP'}`}>
      <FloatingField
        name={[fieldName, 'failedCallsBeforeSwitch']}
        watchName={[providerType, 'providers', fieldName, 'failedCallsBeforeSwitch']}
        label={`Số lần ${description} lỗi liên tiếp để đổi Provider`}
        type="number"
        required
        style={STYLES.DEFAULT}
        config={{ number: { min: 1 } }}
      />
    </ConfigSection>
  )
}

export function ConfigSection({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="flex flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4">
      <div className="text-sm font-bold text-[var(--text-primary)]">{title}</div>
      {children}
    </section>
  )
}
