'use client'

import React, { useState } from 'react'
import { Form, Input, Select, DatePicker, Tooltip, Spin } from 'antd'
import { TiArrowSortedDown } from 'react-icons/ti'
import type { FloatingFieldProps, NamePath } from './types'
import {
  hasMeaningfulValue,
  makeSafeClassName,
  normalizeDateRangeValue,
  normalizeDateValue,
  normalizeTimeRangeValue,
  parseBorders,
  toNumber,
  toNumberPercent,
} from './helper'
import { ThousandsInput } from './components/ThousandsInput'
import { DecimalInput } from './components/DecimalInput'
import DateRangeForm from './components/DateRange'
import TimeRangeForm from './components/TimeRange'
import TimeForm from './Time'

const makeDefaultRules = (u: FloatingFieldProps) => {
  if (!u.required) return [] as any[]
  switch (u.type) {
    case 'number':
      return [
        { required: true, message: `Vui lòng nhập ${u.label.toLowerCase()}` },
        () => ({
          validator: (_: any, value: any) => {
            if (value === undefined || value === null || value === '') return Promise.resolve()
            const n = toNumber(value)
            return n !== undefined ? Promise.resolve() : Promise.reject(new Error(`${u.label} không hợp lệ`))
          },
        }),
      ]
    case 'numberPercent':
      return [
        { required: true, message: `Vui lòng nhập ${u.label.toLowerCase()}` },
        () => ({
          validator: (_: any, value: any) => {
            if (value === undefined || value === null || value === '') return Promise.resolve()
            const n = toNumberPercent(value)
            return n !== undefined ? Promise.resolve() : Promise.reject(new Error(`${u.label} không hợp lệ`))
          },
        }),
      ]
    case 'select':
    case 'date':
    case 'date-range':
    case 'time-range':
      return [{ required: true, message: `Vui lòng chọn ${u.label.toLowerCase()}` }]
    default:
      return [{ required: true, message: `Vui lòng nhập ${u.label.toLowerCase()}` }]
  }
}

export default function FloatingField(props: FloatingFieldProps) {
  const {
    name,
    label,
    hideLabel = false,
    type = 'text',
    rules,
    required,
    disabled,
    options = [],
    validateTrigger = false,
    watchName,
    value: externalValue,
    onChange: externalOnChange,
    tabFillValue,
    clearOnChange,
    clearOnChangeIf,
    config = {},
    style = {},
  } = props

  const form = Form.useFormInstance()
  const [focused, setFocused] = useState(false)

  const { className = '', fieldClassName = '', wrapperClassName, gapPx = 3, topBg = '#fff' } = style

  const {
    select: selectCfg = {},
    date: dateCfg = {},
    time: timeCfg = {},
    number: numCfg = {},
    prefix,
    suffix,
    loading,
    allowClear = true,
  } = config

  const { mode = 'single', showAvatar = false, withAllOption = false, maxTagCount = 2, showSearch = true } = selectCfg
  const {
    format: dateFormat = 'DD/MM/YYYY',
    placeholderRange,
    disabledDate,
    showTime = false,
    timeFormat = 'HH:mm',
    needConfirm: dateNeedConfirm = false,
  } = dateCfg
  const { needConfirm: timeNeedConfirm } = timeCfg
  const { min, max } = numCfg
  const autoPicker = showTime ? undefined : dateFormat === 'MM/YYYY' ? 'month' : dateFormat === 'YYYY' ? 'year' : 'date'
  const nameKey = name ? (Array.isArray(name) ? name.map(makeSafeClassName).join('-') : makeSafeClassName(name)) : 'floating-field'
  const wrapCls = wrapperClassName ?? `ff-${nameKey}`
  const ALL_VALUE = 'ALL_OPTIONS_KEY'
  const selectTypes = ['select']
  let baseColor = '#A3CCFF'
  let focusColor = '#2350DB'

  if (selectTypes.includes(type)) {
    const { base, focus } = parseBorders(fieldClassName)
    baseColor = base ?? '#A3CCFF'
    focusColor = focus ?? '#2350DB'
  }

  const triggerChange = (changedValue: any) => {
    if (form) {
      const targetPath = watchName || name

      if (targetPath) {
        form.setFieldValue(targetPath, changedValue)

        if (clearOnChange) {
          const fields = Array.isArray(clearOnChange) ? clearOnChange : [clearOnChange]
          const shouldClear = !clearOnChangeIf || clearOnChangeIf(changedValue)
          if (shouldClear) {
            fields.forEach((f) => {
              form.setFieldValue(f, undefined)
            })
          }
        }
      }
    }

    if (externalOnChange) externalOnChange(changedValue)
  }

  const bindFocus = {
    onFocus: () => setFocused(true),
    onBlur: () => setFocused(false),
  }

  const renderControl = (currentVal: any) => {
    // Props dùng chung cho các input cơ bản
    const commonProps = {
      ...bindFocus,
      placeholder: ' ',
      disabled,
      value: currentVal,
      onChange: (val: any) => {
        const finalVal = val?.target ? val.target.value : val
        triggerChange(finalVal)
      },
    }

    if (type === 'select') {
      const isTagsSingle = mode === 'tags-single'
      const isMulti = mode === 'multiple' || mode === 'tags'
      const antMode = mode === 'single' ? undefined : mode === 'tags-single' ? 'tags' : mode
      const hasOptions = Array.isArray(options) && options.length > 0

      const isAllSelected =
        isMulti &&
        hasOptions &&
        Array.isArray(currentVal) &&
        options.every((opt: any) => currentVal.some((value: any) => String(value) === String(opt.value)))

      const allLabel = isAllSelected ? 'Bỏ chọn tất cả' : 'Tất cả'

      const finalOptions = withAllOption && hasOptions && mode !== 'tags' ? [{ label: allLabel, value: ALL_VALUE }, ...options] : options
      const optionGroups = new Map<string | undefined, typeof finalOptions>()
      for (const option of finalOptions) {
        const group = option.group
        const groupedOptions = optionGroups.get(group) ?? []
        groupedOptions.push(option)
        optionGroups.set(group, groupedOptions)
      }

      const handleSelectChange = (val: any) => {
        if (isMulti && withAllOption && Array.isArray(val) && val.includes(ALL_VALUE)) {
          triggerChange(isAllSelected ? [] : options.map((option: any) => option.value))

          return
        }

        triggerChange(val)
      }
      const renderMaxTagPlaceholder = (omitted: any[]) => (
        <Tooltip
          title={
            <div className="flex flex-col gap-1">
              {omitted.map((item: any) => (
                <div key={item.value}>{item.label}</div>
              ))}
            </div>
          }
        >
          <span>{`+${omitted.length}`}</span>
        </Tooltip>
      )

      const renderOptionLabel = (label: any, className = '') => {
        const text = String(label || '')

        return (
          <Tooltip title={text}>
            <span className={`block min-w-0 truncate ${className}`}>{text}</span>
          </Tooltip>
        )
      }

      return (
        <Select
          size="large"
          {...commonProps}
          mode={antMode}
          rootClassName={wrapCls}
          onChange={handleSelectChange}
          className={`w-full ${isMulti ? 'fl-multi-select' : ''} ${isTagsSingle ? 'fl-tags-single' : ''}`}
          maxTagCount={isMulti ? (loading ? 0 : maxTagCount) : undefined}
          maxTagPlaceholder={isMulti ? (loading ? () => <span>Đang tải dữ liệu...</span> : renderMaxTagPlaceholder) : undefined}
          suffixIcon={<TiArrowSortedDown style={{ fontSize: 14 }} />}
          showSearch={showSearch}
          allowClear={allowClear}
          optionFilterProp="label"
          filterOption={(input, option) =>
            String(option?.label ?? '')
              .toLowerCase()
              .includes(input.toLowerCase())
          }
          notFoundContent={
            loading ? (
              <div className="flex items-center justify-center py-3">
                <Spin size="small" />
              </div>
            ) : null
          }
          optionLabelProp={isMulti || !showAvatar ? undefined : 'data-selected'}
          labelRender={(props) => {
            const option = finalOptions.find((opt: any) => String(opt.value) === String(props.value))

            if (loading) {
              return 'Đang tải dữ liệu...'
            }

            const label = option?.label || props.label || props.value

            if (showAvatar && option) {
              const isAll = option?.value === ALL_VALUE

              return (
                <div className="flex min-w-0 items-center gap-2">
                  <span className="min-w-0 truncate">{String(label || '')}</span>
                </div>
              )
            }

            return renderOptionLabel(label)
          }}
        >
          {showAvatar
            ? (finalOptions as any[]).map((d: any) => {
                const isAll = d?.value === ALL_VALUE
                const label = String(d?.label || '')

                const node = (
                  <div className="flex min-w-0 items-center gap-2">
                    <span className="min-w-0 truncate">{label}</span>
                  </div>
                )

                return (
                  <Select.Option key={String(d.value)} value={d.value} label={label} data-selected={node}>
                    {node}
                  </Select.Option>
                )
              })
            : null}

          {!showAvatar
            ? Array.from(optionGroups, ([group, groupOptions]) => {
                const renderedOptions = groupOptions.map((opt: any) => {
                  const label = String(opt?.label || '')

                  return (
                    <Select.Option key={String(opt.value)} value={opt.value} label={label}>
                      {renderOptionLabel(label)}
                    </Select.Option>
                  )
                })

                return group ? (
                  <Select.OptGroup key={group} label={group}>
                    {renderedOptions}
                  </Select.OptGroup>
                ) : (
                  renderedOptions
                )
              })
            : null}
        </Select>
      )
    }
    if (type === 'number') {
      return <ThousandsInput {...commonProps} className={`w-full h-10 rounded-lg ${fieldClassName ?? ''}`} />
    }
    if (type === 'numberPercent') {
      return <DecimalInput {...commonProps} className={`w-full h-10 rounded-lg ${fieldClassName ?? ''}`} />
    }
    if (type === 'password') {
      return (
        <Input.Password
          {...commonProps}
          className={`w-full h-10 rounded-lg ${fieldClassName ?? ''}`}
          autoComplete="new-password"
          visibilityToggle
        />
      )
    }
    if (type === 'date') {
      return (
        <DatePicker
          rootClassName={wrapCls}
          {...commonProps}
          format={showTime ? `${dateFormat} ${timeFormat}` : dateFormat}
          picker={autoPicker as any}
          className={`w-full h-10 rounded-lg ${fieldClassName ?? ''}`}
          allowClear={allowClear}
          disabledDate={disabledDate}
          showTime={
            showTime
              ? {
                  format: timeFormat,
                }
              : false
          }
        />
      )
    }

    if (type === 'textarea') {
      return (
        <Input.TextArea
          rootClassName={wrapCls}
          {...commonProps}
          onKeyDown={(event) => {
            if (event.key === 'Tab' && !event.shiftKey && tabFillValue && !String(currentVal ?? '').trim()) {
              triggerChange(tabFillValue)
            }
          }}
          className={`w-full rounded-lg ${fieldClassName ?? ''}`}
          autoSize={{ minRows: 3, maxRows: 6 }}
        />
      )
    }
    return (
      <Input
        {...commonProps}
        onKeyDown={(event) => {
          if (event.key === 'Tab' && !event.shiftKey && tabFillValue && !String(currentVal ?? '').trim()) {
            triggerChange(tabFillValue)
          }
        }}
        prefix={prefix}
        rootClassName={wrapCls}
        allowClear={loading ? false : (allowClear ?? false)}
        className={`w-full h-10 rounded-lg ${fieldClassName ?? ''}`}
        suffix={loading ? <Spin size="small" /> : (suffix ?? null)}
      />
    )
  }

  const shouldUpdateField = (previousValues: any, currentValues: any) => {
    if (!watchName) return true

    const path = Array.isArray(watchName) ? watchName : [watchName]
    const getValue = (values: any) => path.reduce((current: any, key: any) => current?.[key], values)

    return getValue(previousValues) !== getValue(currentValues)
  }

  return (
    <Form.Item shouldUpdate={shouldUpdateField} noStyle>
      {() => {
        const path: NamePath = (watchName as any) ?? (name as any)

        const rawFromStore = externalValue !== undefined ? externalValue : form && path ? form.getFieldValue(path) : undefined

        let raw = rawFromStore

        if (type === 'date') {
          raw = normalizeDateValue(rawFromStore)
        } else if (type === 'date-range') {
          raw = normalizeDateRangeValue(rawFromStore)
        } else if (type === 'time-range') {
          raw = normalizeTimeRangeValue(rawFromStore)
        }

        const errs = form && name ? form.getFieldError(path) : []
        const hasError = errs.length > 0

        const hasValue =
          type === 'date-range' || type === 'time-range'
            ? Array.isArray(raw) && (hasMeaningfulValue(raw?.[0]) || hasMeaningfulValue(raw?.[1]))
            : Array.isArray(raw)
              ? raw.some(hasMeaningfulValue)
              : hasMeaningfulValue(raw)

        const floated = hideLabel ? false : focused || hasValue
        const shouldHideFloatingLabel = ((type === 'date-range' || type === 'time-range') && !floated) || (hideLabel && hasValue)

        const bgStyle = floated
          ? {
              backgroundImage: `linear-gradient(to bottom, transparent calc(50% - ${gapPx}px), ${topBg} calc(50% - ${gapPx}px), ${topBg} calc(50% + 2px), transparent calc(50% + 0.5px))`,
              backgroundRepeat: 'no-repeat',
              backgroundSize: '100% 100%',
            }
          : undefined

        const labelTopClass = floated ? 'top-0' : type === 'textarea' ? 'top-5' : 'top-1/2'
        const labelLeftClass = prefix && !floated ? 'left-7' : 'left-3'
        const MainContent = (
          <div className={`relative ${wrapCls}`}>
            <span
              className={[
                'pointer-events-none absolute left-3 px-1 transition-all duration-150 z-30 text-[14px] -translate-y-1/2',
                hasError ? 'text-[#ff4d4f]' : 'text-[#8c8c8c]',
                labelTopClass,
                labelLeftClass,
                shouldHideFloatingLabel ? 'opacity-0' : 'opacity-100',
              ].join(' ')}
              style={bgStyle as any}
            >
              {label}
              {required ? <span className="text-[#ff4d4f] ml-[2px]">*</span> : null}
            </span>

            {type === 'date-range' ? (
              <DateRangeForm
                {...bindFocus}
                value={raw}
                onChange={triggerChange}
                floated={floated}
                placeholderRange={placeholderRange as any}
                required={required}
                disabled={disabled}
                dateFormat={dateFormat}
                picker={autoPicker as any}
                allowClear={allowClear}
                needConfirm={dateNeedConfirm ?? true}
                fieldClassName={fieldClassName}
              />
            ) : type === 'time-range' ? (
              <TimeRangeForm
                {...bindFocus}
                value={raw}
                onChange={triggerChange}
                floated={floated}
                placeholderRange={placeholderRange as any}
                required={required}
                disabled={disabled}
                fieldClassName={fieldClassName}
                allowClear={allowClear}
                needConfirm={timeNeedConfirm}
              />
            ) : type === 'time' ? (
              <TimeForm
                {...bindFocus}
                value={raw}
                onChange={triggerChange}
                disabled={disabled}
                fieldClassName={fieldClassName}
                allowClear={allowClear}
                needConfirm={timeNeedConfirm}
                wrapCls={wrapCls}
              />
            ) : (
              renderControl(raw)
            )}
          </div>
        )

        const GlobalStyle = (
          <style>{`
             .${wrapCls} .ant-select-selector {
               height: 40px !important;
               border-radius: 8px !important;
               border-color: ${hasError ? '#ff4d4f' : baseColor} !important;
             }

             .${wrapCls}.ant-select-focused .ant-select-selector,
             .${wrapCls}:focus-within .ant-select-selector {
               border-color: ${hasError ? '#ff4d4f' : focusColor} !important;
               box-shadow: ${hasError ? '0 0 0 2px rgba(255, 77, 79, 0.1)' : 'none'} !important;
             }

             .${wrapCls}:not(.ant-select-disabled):hover .ant-select-selector {
               border-color: ${hasError ? '#ff4d4f' : '#4096ff'} !important;
             }
             .${wrapCls} .ant-select-selection-item {
               font-weight: 500 !important;
               margin-left: 6px !important;
             }

             /* Disable Input  */
             .${wrapCls} .ant-input.ant-input-disabled,
             .${wrapCls} .ant-input[disabled] {
               border-color: ${baseColor} !important;
               background-color: #f5f5f5 !important;
             }
             .${wrapCls} .ant-input-affix-wrapper-disabled {
               border-color: ${baseColor} !important;
             }

             /* Disable DatePicker (Single) và DateRangePicker */
             .${wrapCls} .ant-picker.ant-picker-disabled {
               border-color: ${baseColor} !important;
               background-color: #f5f5f5 !important;
             }
             .${wrapCls} .ant-picker-disabled input {
               color: rgba(0, 0, 0, 0.45) !important;
             }

             .fl-multi-select .ant-select-selector .ant-select-selection-wrap {
               align-self: center !important;
             }

             .fl-tags-single .ant-select-selector .ant-select-selection-wrap {
               align-self: normal !important;
             }
             .fl-tags-single .ant-select-selection-item-remove {
               display: none !important;
             }

             .fl-tags-single .ant-select-selection-overflow {
               flex-wrap: nowrap !important;
               overflow: hidden !important;
               align-items: center !important;
             }

             .fl-tags-single .ant-select-selection-overflow-item {
               max-width: 100% !important;
             }
             .fl-tags-single .ant-select-selection-item {
               background: transparent !important;
               border: none !important;
               box-shadow: none !important;
               padding-inline-start: 2px !important;
               padding-inline-end: 2px !important;
               margin-inline-end: 0 !important;
               border-radius: 0 !important;
               color: inherit !important;
               height: auto !important;
               line-height: 1.4 !important;
             }

             // Date-time
             .ff-time-range-popup .ant-picker-time-panel-column::after {
               height: 0 !important;
             }

             .ff-time-range-popup .ant-picker-time-panel-column {
               overscroll-behavior: contain;
             }

             .${wrapCls} .ant-picker-time-panel-column::after {
               height: 0 !important;
             }

             .${wrapCls} .ant-picker-time-panel-column {
               overscroll-behavior: contain;
             }
           `}</style>
        )
        if (!name) {
          return (
            <div className={className}>
              {MainContent}
              {GlobalStyle}
            </div>
          )
        }

        return (
          <Form.Item
            className={`!mb-0 ${className ?? ''}`}
            validateStatus={hasError ? 'error' : undefined}
            help={hasError ? errs[0] : undefined}
          >
            <Form.Item
              name={name as any}
              rules={[...makeDefaultRules(props), ...(rules ?? [])]}
              validateTrigger={validateTrigger ? ['onChange', 'onBlur'] : undefined}
              noStyle
              getValueProps={(val) => {
                if (type === 'date-range') return { value: normalizeDateRangeValue(val) ?? [null, null] }
                if (type === 'date') return { value: normalizeDateValue(val) }
                if (type === 'time-range') return { value: normalizeTimeRangeValue(val) }

                return { value: val }
              }}
            >
              {MainContent}
              {GlobalStyle}
            </Form.Item>
          </Form.Item>
        )
      }}
    </Form.Item>
  )
}
