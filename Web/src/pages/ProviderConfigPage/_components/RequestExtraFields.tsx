import FloatingField from '@/components/FloatingField'
import { STYLES } from '@/components/FloatingField/floating-presets'

type Props = {
  configType: 'proxy' | 'gmail' | 'phone' | 'ipLookup'
  fieldName: number
  prefix?: string
  headerExample?: string
  bodyExample?: string
}

export default function RequestExtraFields({
  configType,
  fieldName,
  prefix = '',
  headerExample = '{"X-API-KEY":"{{apiKey}}"}',
  bodyExample = '{"service":"{{serviceCode}}"}',
}: Props) {
  const key = (suffix: string) => (prefix ? `${prefix}${suffix}` : `${suffix[0].toLowerCase()}${suffix.slice(1)}`)
  const path = (suffix: string) => [fieldName, key(suffix)]
  const watchPath = (suffix: string) => [configType, 'providers', fieldName, key(suffix)]
  return (
    <div className="mt-4 grid grid-cols-1 gap-4">
      <FloatingField
        name={path('BearerToken')}
        watchName={watchPath('BearerToken')}
        label="Bearer token"
        type="password"
        style={STYLES.DEFAULT}
      />
      <FloatingField
        name={path('Headers')}
        watchName={watchPath('Headers')}
        label={`Headers JSON, vd: ${headerExample}`}
        type="textarea"
        tabFillValue={headerExample}
        style={STYLES.DEFAULT}
      />
      <FloatingField
        name={path('Body')}
        watchName={watchPath('Body')}
        label={`Body JSON/text, vd: ${bodyExample}`}
        type="textarea"
        tabFillValue={bodyExample}
        style={STYLES.DEFAULT}
      />
    </div>
  )
}
