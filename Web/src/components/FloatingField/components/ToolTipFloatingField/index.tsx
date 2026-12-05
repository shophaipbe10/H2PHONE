import { Form, Tooltip } from 'antd'
import React from 'react'

type ToolTipFloatingFieldFormProps = {
  name: any
  placement?: 'top' | 'bottom' | 'left' | 'right'
  children: React.ReactNode
}
export default function ToolTipFloatingFieldForm({ name, placement = 'top', children }: ToolTipFloatingFieldFormProps) {
  return (
    <Form.Item shouldUpdate noStyle>
      {(f) => {
        const val = f.getFieldValue(name)
        const title = val !== undefined && val !== null && String(val).trim() !== '' ? String(val) : null
        return (
          <Tooltip title={title} placement={placement} mouseEnterDelay={0.2}>
            <span className='block w-full'>{children}</span>
          </Tooltip>
        )
      }}
    </Form.Item>
  )
}
