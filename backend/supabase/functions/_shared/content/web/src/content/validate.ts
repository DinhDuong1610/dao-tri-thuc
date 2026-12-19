// GENERATED from web/src/content — do not edit; run tools/backend/sync-content-validator.py
/**
 * Bản TypeScript của tools/content/validate.py: cùng thứ tự kiểm, cùng đường dẫn,
 * cùng mã lỗi và thông điệp. Schema walker chỉ hỗ trợ các keyword có trong
 * content/schema/question-set.schema.json (giống bản Python). Lỗi SCHEMA chặn bước ngữ nghĩa.
 * Sửa luật ở đây thì phải sửa cả validate.py (test parity so với kết quả Python).
 */
import schemaJson from '../../../content/schema/question-set.schema.json' with { type: 'json' }
import learningConfig from '../../../content/config/learning.json' with { type: 'json' }
import type { ContentErrorCode, ContentIssue } from './types.ts'

type Json = null | boolean | number | string | Json[] | { [key: string]: Json }
type Schema = { [key: string]: unknown }

const ROOT_SCHEMA = schemaJson as unknown as Schema

// Ký tự mà str.strip()/str.isspace() của Python coi là khoảng trắng (khác String.prototype.trim()).
const PY_WS = '\\t\\n\\v\\f\\r\\x1c-\\x1f \\x85\\xa0\\u1680\\u2000-\\u200a\\u2028\\u2029\\u202f\\u205f\\u3000'
const PY_STRIP = new RegExp(`^[${PY_WS}]+|[${PY_WS}]+$`, 'g')

/** str.strip() của Python. */
export function pyStrip(text: string): string {
  return text.replace(PY_STRIP, '')
}

function isObject(value: unknown): value is { [key: string]: Json } {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

const TYPES: Record<string, (v: unknown) => boolean> = {
  object: isObject,
  array: (v) => Array.isArray(v),
  string: (v) => typeof v === 'string',
  integer: (v) => typeof v === 'number' && Number.isInteger(v),
  boolean: (v) => typeof v === 'boolean',
}

// JSON true và số 1 phải khác nhau khi so sánh const/enum (=== đã phân biệt).
function equal(left: unknown, right: unknown): boolean {
  return left === right
}

function childPath(path: string, key: string): string {
  return `${path}.${key}`.replace(/^\.+/, '')
}

export function schemaErrors(value: unknown, schema: Schema, root: Schema = ROOT_SCHEMA, path = ''): ContentIssue[] {
  const errors: ContentIssue[] = []
  const add = (message: string, at: string = path, code: ContentErrorCode = 'SCHEMA') => {
    errors.push({ path: at || '$', code, message })
  }

  if (typeof schema.$ref === 'string') {
    let target: unknown = root
    for (const part of schema.$ref.replace(/^#\//, '').split('/')) target = (target as Schema)[part]
    return schemaErrors(value, target as Schema, root, path)
  }
  if (typeof schema.type === 'string' && !TYPES[schema.type](value)) {
    add(`Phải có kiểu ${schema.type}.`)
    return errors
  }
  if ('const' in schema && !equal(value, schema.const)) add('Giá trị không đúng hằng số quy định.')
  if (Array.isArray(schema.enum) && !schema.enum.some((x) => equal(value, x))) {
    add('Giá trị không nằm trong danh sách cho phép.')
  }
  if (Array.isArray(schema.oneOf)) {
    const branches = (schema.oneOf as Schema[]).map((branch) => schemaErrors(value, branch, root, path))
    if (branches.filter((b) => b.length === 0).length !== 1) {
      // Chọn nhánh theo kind để đường dẫn lỗi có ích khi soạn đề.
      const matching = (schema.oneOf as Schema[]).filter((branch) => {
        const kind = ((branch.properties as Schema | undefined)?.kind as Schema | undefined)?.const
        return isObject(value) && value.kind === kind
      })
      if (matching.length === 1) errors.push(...schemaErrors(value, matching[0], root, path))
      else add('Câu hỏi phải khớp đúng một dạng câu được hỗ trợ.')
    }
  }
  if (isObject(value)) {
    for (const key of (schema.required as string[] | undefined) ?? []) {
      if (!(key in value)) {
        const missingApproval = key === 'approval' && value.status === 'approved'
        add(`Thiếu trường bắt buộc ${key}.`, childPath(path, key), missingApproval ? 'APPROVAL_MISSING' : 'SCHEMA')
      }
    }
    const properties = (schema.properties as Record<string, Schema> | undefined) ?? {}
    for (const [key, item] of Object.entries(value)) {
      const at = childPath(path, key)
      if (Object.prototype.hasOwnProperty.call(properties, key)) errors.push(...schemaErrors(item, properties[key], root, at))
      else if (schema.additionalProperties === false) add('Trường không được phép.', at)
    }
    if (isObject(schema.if) && schemaErrors(value, schema.if as Schema, root, path).length === 0) {
      errors.push(...schemaErrors(value, (schema.then as Schema | undefined) ?? {}, root, path))
    }
  }
  if (Array.isArray(value)) {
    if (value.length < ((schema.minItems as number | undefined) ?? 0)) add('Mảng không đủ phần tử.')
    value.forEach((item, i) => {
      if (schema.items) errors.push(...schemaErrors(item, schema.items as Schema, root, `${path}[${i}]`))
    })
  }
  // Python đếm theo code point.
  if (typeof value === 'string' && [...value].length < ((schema.minLength as number | undefined) ?? 0)) {
    add('Chuỗi không được rỗng.')
  }
  if (typeof value === 'number' && typeof schema.minimum === 'number' && value < schema.minimum) {
    add('Số nhỏ hơn giá trị tối thiểu.')
  }
  return errors
}

export interface ValidatorConfig {
  minVariantsPerRequirement: number
}

const TRIMMED_KEYS = new Set(['title', 'prompt', 'explanation', 'text', 'answerDisplay', 'acceptedAnswers', 'correctOptionId'])

/* eslint-disable @typescript-eslint/no-explicit-any -- dữ liệu đã qua schema, truy cập như validate.py */
export function validateQuestionSet(data: unknown, config: ValidatorConfig = learningConfig): ContentIssue[] {
  const minimum = config?.minVariantsPerRequirement
  if (!Number.isInteger(minimum) || minimum < 0) {
    throw new Error('Cấu hình minVariantsPerRequirement phải là số nguyên không âm.')
  }
  const errors = schemaErrors(data, ROOT_SCHEMA)
  if (errors.some((e) => e.code === 'SCHEMA')) return errors

  const add = (path: string, code: ContentErrorCode, message: string) => errors.push({ path, code, message })

  const strings = (value: unknown, path = '', trim = false): void => {
    if (typeof value === 'string') {
      if (value.normalize('NFC') !== value || (trim && value !== pyStrip(value))) {
        add(path, 'NOT_NFC', 'Chuỗi phải chuẩn NFC và không có khoảng trắng đầu/cuối.')
      }
    } else if (isObject(value)) {
      for (const [key, item] of Object.entries(value)) strings(item, childPath(path, key), TRIMMED_KEYS.has(key))
    } else if (Array.isArray(value)) {
      value.forEach((item, i) => strings(item, `${path}[${i}]`, trim))
    }
  }

  const set = data as any
  strings(set)
  const requirements: any[] = set.requirements
  const codes = new Set<string>()
  const questionCodes = new Set<string>()
  requirements.forEach((requirement, i) => {
    const path = `requirements[${i}]`
    if (codes.has(requirement.code)) add(`${path}.code`, 'DUPLICATE_CODE', 'Mã yêu cầu bị trùng trong bộ đề.')
    codes.add(requirement.code)
    const questions: any[] = requirement.questions
    if (questions.filter((q) => q.role === 'original').length !== 1) {
      add(`${path}.questions`, 'ORIGINAL_COUNT', 'Mỗi yêu cầu phải có đúng một câu gốc.')
    }
    if (questions.filter((q) => q.role === 'variant').length < minimum) {
      add(`${path}.questions`, 'TOO_FEW_VARIANTS', `Cần ít nhất ${minimum} biến thể.`)
    }
    questions.forEach((question, j) => {
      const qpath = `${path}.questions[${j}]`
      if (questionCodes.has(question.code)) add(`${qpath}.code`, 'DUPLICATE_CODE', 'Mã câu bị trùng trong bộ đề.')
      questionCodes.add(question.code)
      if (!pyStrip(question.explanation)) add(`${qpath}.explanation`, 'EMPTY_EXPLANATION', 'Lời giải không được rỗng.')
      if (question.kind === 'singleChoice') {
        const options: { id: string; text: string }[] = question.options
        if (options.length < 2 || options.length > 4) add(`${qpath}.options`, 'OPTION_COUNT', 'Cần từ 2 đến 4 lựa chọn.')
        const ids = options.map((o) => o.id)
        if (new Set(ids).size !== ids.length || ids.some((x) => !['a', 'b', 'c', 'd'].includes(x))) {
          add(`${qpath}.options`, 'OPTION_ID', 'Mã lựa chọn phải khác nhau và thuộc a–d.')
        }
        if (!ids.includes(question.correctOptionId)) {
          add(`${qpath}.correctOptionId`, 'CORRECT_OPTION', 'Đáp án đúng phải thuộc các lựa chọn.')
        }
        const texts = options.map((o) => pyStrip(o.text.normalize('NFC')))
        if (new Set(texts).size !== texts.length) {
          add(`${qpath}.options`, 'DUPLICATE_OPTION_TEXT', 'Các lựa chọn không được trùng chữ.')
        }
      }
      if (question.kind === 'shortAnswer') {
        const answers: string[] = question.acceptedAnswers
        if (answers.length === 0 || answers.some((a) => !pyStrip(a))) {
          add(`${qpath}.acceptedAnswers`, 'EMPTY_ACCEPTED', 'Phải có đáp án và mọi đáp án phải khác rỗng.')
        }
      }
    })
  })
  const sizes: number[] = set.waveGroupSizes
  if (
    requirements.some((r) => !(r.waveGroup >= 1 && r.waveGroup <= sizes.length)) ||
    sizes.some((size, i) => requirements.filter((r) => r.waveGroup === i + 1).length !== size)
  ) {
    add('waveGroupSizes', 'WAVE_GROUP_SIZE', 'Số yêu cầu mỗi đợt không khớp khai báo.')
  }
  if (!(set.passThreshold >= 1 && set.passThreshold <= requirements.length)) {
    add('passThreshold', 'THRESHOLD_RANGE', 'Ngưỡng đạt phải từ 1 đến số yêu cầu.')
  }
  ;(set.mandatoryRequirementCodes as string[]).forEach((code, i) => {
    if (!codes.has(code)) add(`mandatoryRequirementCodes[${i}]`, 'MANDATORY_UNKNOWN', 'Mã yêu cầu bắt buộc không tồn tại.')
  })
  const orders = requirements.map((r) => r.order as number).sort((a, b) => a - b)
  if (orders.some((n, i) => n !== i + 1)) {
    add('requirements', 'ORDER', 'Thứ tự phải khác nhau và liên tục từ 1 đến số yêu cầu.')
  }
  return errors
}
/* eslint-enable @typescript-eslint/no-explicit-any */

/** Đọc chuỗi JSON như read_json của Python (JSON.parse đã từ chối NaN/Infinity); bỏ BOM đầu file. */
export function parseSetJson(text: string): unknown {
  return JSON.parse(text.replace(/^\uFEFF/, ''))
}
