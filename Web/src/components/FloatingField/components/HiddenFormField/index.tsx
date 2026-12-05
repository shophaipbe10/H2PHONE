import { Form, Input } from 'antd'

type HiddenFormFieldProps = {
  name: any
  component?: React.ComponentType<any>
  valuePropName?: string
  normalize?: (value: any, prevValue: any, allValues: any) => any
  getValueFromEvent?: (...args: any[]) => any
  initialValue?: any
  rules?: any[]
}
export default function HiddenFormField({
  name,
  component: Comp = Input,
  valuePropName,
  normalize,
  getValueFromEvent,
  initialValue,
  rules = []
}: HiddenFormFieldProps) {
  return (
    <Form.Item
      name={name}
      hidden
      initialValue={initialValue}
      valuePropName={valuePropName}
      normalize={normalize}
      getValueFromEvent={getValueFromEvent}
      rules={rules}
    >
      <Comp />
    </Form.Item>
  )
}
