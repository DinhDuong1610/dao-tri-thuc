import { describe, expect, it } from 'vitest'
import { readdirSync, readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { parseSetJson, pyStrip, validateQuestionSet } from './validate'
import { CONTENT_ERROR_CODES } from './types'
import parity from './__fixtures__/python-parity.json'

const REPO = resolve(import.meta.dirname, '../../..')
const VECTORS = resolve(REPO, 'content/test-vectors/content-validation')
const load = (path: string) => parseSetJson(readFileSync(path, 'utf-8'))
const expected = load(resolve(VECTORS, 'expected.json')) as Record<string, string[]>
const listJson = (dir: string) => readdirSync(dir).filter((f) => f.endsWith('.json')).sort()

describe('validator TS — toàn bộ vector content-validation', () => {
  const valid = listJson(resolve(VECTORS, 'valid'))
  const invalid = listJson(resolve(VECTORS, 'invalid'))

  it('có đủ vector', () => {
    expect(valid.length).toBeGreaterThanOrEqual(2)
    expect(invalid.length).toBeGreaterThanOrEqual(28)
  })

  it.each(valid)('valid/%s không có lỗi', (name) => {
    expect(validateQuestionSet(load(resolve(VECTORS, 'valid', name)))).toEqual([])
  })

  it.each(invalid)('invalid/%s cho đúng tập mã lỗi trong expected.json', (name) => {
    expect(expected[name], 'expected.json thiếu file này').toBeDefined()
    const codes = new Set(validateQuestionSet(load(resolve(VECTORS, 'invalid', name))).map((e) => e.code))
    expect([...codes].sort()).toEqual([...new Set(expected[name])].sort())
  })

  it('expected.json không có mục thừa', () => {
    expect(Object.keys(expected).filter((n) => !invalid.includes(n))).toEqual([])
  })

  it('mọi mã lỗi đều có vector và validator chỉ phát mã trong hợp đồng', () => {
    const covered = new Set(Object.values(expected).flat())
    expect(CONTENT_ERROR_CODES.filter((c) => !covered.has(c))).toEqual([])
    for (const name of invalid) {
      for (const e of validateQuestionSet(load(resolve(VECTORS, 'invalid', name)))) {
        expect(CONTENT_ERROR_CODES).toContain(e.code)
      }
    }
  })
})

describe('parity với tools/content/validate.py (đường dẫn, mã, thông điệp)', () => {
  it.each(Object.keys(parity))('%s', (rel) => {
    const actual = validateQuestionSet(load(resolve(REPO, rel)))
    expect(actual).toEqual((parity as Record<string, unknown>)[rel])
  })
})

describe('luật riêng', () => {
  const base = () => load(resolve(VECTORS, 'valid', 'approved-minimal.json')) as Record<string, unknown>

  it('pyStrip giống str.strip() của Python', () => {
    expect(pyStrip('\u001c a \u0085')).toBe('a')
    expect(pyStrip('\uFEFFa')).toBe('\uFEFFa')
  })

  it('true không bằng số 1 khi so const', () => {
    const data = { ...base(), schemaVersion: true }
    expect(validateQuestionSet(data).map((e) => e.code)).toContain('SCHEMA')
  })

  it('cấu hình biến thể sai thì ném lỗi', () => {
    expect(() => validateQuestionSet(base(), { minVariantsPerRequirement: -1 })).toThrow()
  })

  it('không phải object → SCHEMA ở $', () => {
    expect(validateQuestionSet([])).toEqual([{ path: '$', code: 'SCHEMA', message: 'Phải có kiểu object.' }])
  })
})
