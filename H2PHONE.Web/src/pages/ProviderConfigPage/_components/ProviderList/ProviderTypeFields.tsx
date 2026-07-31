import type { ReactNode } from 'react'
import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import type { ProviderConfigTabKey } from '@/types/providerConfig.type'

type ProviderFieldProps = {
  fieldName: number
}

const HTTP_METHOD_OPTIONS = ['GET', 'POST', 'PUT', 'PATCH', 'DELETE'].map((value) => ({ label: value, value }))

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
          <FloatingField name={[fieldName, 'getProxyMethod']} label="Method" type="select" options={HTTP_METHOD_OPTIONS} required style={STYLES.DEFAULT} />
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

export function GmailProviderFields({ fieldName }: ProviderFieldProps) {
  return (
    <>
      <ConfigSection title="API tài khoản Gmail">
        <div className="grid grid-cols-1 gap-4 md:grid-cols-[140px_1fr_1fr]">
          <FloatingField name={[fieldName, 'getAccountMethod']} label="Method" type="select" options={HTTP_METHOD_OPTIONS} required style={STYLES.DEFAULT} />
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
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-[140px_1fr_1fr_1fr]">
          <FloatingField name={[fieldName, 'getOtpMethod']} label="Method" type="select" options={HTTP_METHOD_OPTIONS} required style={STYLES.DEFAULT} />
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

export function PhoneProviderFields({ fieldName }: ProviderFieldProps) {
  return (
    <>
      <ConfigSection title="API số điện thoại">
        <div className="grid grid-cols-1 gap-4 md:grid-cols-[140px_1fr_1fr]">
          <FloatingField name={[fieldName, 'getPhoneMethod']} label="Method" type="select" options={HTTP_METHOD_OPTIONS} required style={STYLES.DEFAULT} />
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
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-[140px_1fr_1fr_1fr]">
          <FloatingField name={[fieldName, 'getOtpMethod']} label="Method" type="select" options={HTTP_METHOD_OPTIONS} required style={STYLES.DEFAULT} />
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

export function ConfigSection({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="flex flex-col gap-4 rounded-xl border border-[#AAD6FF] bg-white p-4">
      <div className="text-sm font-bold text-[var(--text-primary)]">{title}</div>
      {children}
    </section>
  )
}
