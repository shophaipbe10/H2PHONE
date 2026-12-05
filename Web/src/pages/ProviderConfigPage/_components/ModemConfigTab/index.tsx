import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'
import ActionButton from '@/components/ActionButton'
import { useTestModemLoginMutation } from '@/services/options.service'
import type { ProviderConfig } from '@/types/providerConfig.type'
import { notiError } from '@/utils/notiError'
import { Alert, Form } from 'antd'
import { LoginOutlined } from '@ant-design/icons'
import { useState } from 'react'

export default function ModemConfigTab() {
  const form = Form.useFormInstance<ProviderConfig>()
  const [testModemLogin, { isLoading: testing }] = useTestModemLoginMutation()
  const [result, setResult] = useState<{ success: boolean; message: string } | null>(null)

  const handleTest = async () => {
    setResult(null)
    const modem = form.getFieldValue('modem') as ProviderConfig['modem']
    if (!modem?.baseUrl?.trim() || !modem?.username?.trim() || !modem?.password) {
      setResult({ success: false, message: 'Vui lòng nhập địa chỉ, tài khoản và mật khẩu modem WF.' })
      return
    }
    try {
      const response = await testModemLogin(modem).unwrap()
      setResult({ success: response.status === 'Success', message: response.message })
    } catch (error) {
      setResult({ success: false, message: 'Không thể kiểm tra đăng nhập modem WF.' })
      notiError(error, 'Không thể kiểm tra đăng nhập modem WF')
    }
  }

  return (
    <section className="flex min-w-0 flex-col gap-4 rounded-2xl border border-[#AAD6FF] bg-white p-4 shadow-[0px_4px_4px_0px_#ACC9FF99]">
      <div>
        <h3 className="m-0 text-base font-bold">Đăng nhập modem WF</h3>
        <p className="mb-0 mt-1 text-sm text-[var(--text-tertiary)]">Thông tin đăng nhập giao diện quản trị modem để gửi lệnh reboot.</p>
      </div>
      <div className="grid gap-4 sm:grid-cols-2">
        <div className="sm:col-span-2">
          <FloatingField name={['modem', 'baseUrl']} label="Địa chỉ modem (URL hoặc IP)" required style={STYLES.DEFAULT} />
          <p className="mb-0 mt-1 text-xs text-[var(--text-tertiary)]">Ví dụ: http://192.168.1.2 hoặc 192.168.1.2</p>
        </div>
        <FloatingField name={['modem', 'username']} label="Tài khoản modem" required style={STYLES.DEFAULT} />
        <FloatingField name={['modem', 'password']} label="Mật khẩu modem" type="password" required style={STYLES.DEFAULT} />
      </div>
      <div className="flex flex-col items-start gap-3">
        <ActionButton variant="secondary" icon={<LoginOutlined />} loading={testing} onClick={() => void handleTest()} className="w-full sm:w-auto">
          Test đăng nhập
        </ActionButton>
        {result && <Alert className="w-full" type={result.success ? 'success' : 'error'} showIcon message={result.message} />}
      </div>
    </section>
  )
}
