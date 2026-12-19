// GENERATED from web/src/content — do not edit; run tools/backend/sync-content-validator.py
// Kiểu dữ liệu bộ đề schemaVersion 1 (content/schema/question-set.schema.json).

export type QuestionRole = 'original' | 'variant'

interface QuestionBase {
  code: string
  role: QuestionRole
  prompt: string
  codeBlock?: string
  answerDisplay?: string
  explanation: string
}

export interface SingleChoiceQuestion extends QuestionBase {
  kind: 'singleChoice'
  options: { id: string; text: string }[]
  correctOptionId: string
}

export interface TrueFalseQuestion extends QuestionBase {
  kind: 'trueFalse'
  correctAnswer: boolean
}

export interface ShortAnswerQuestion extends QuestionBase {
  kind: 'shortAnswer'
  acceptedAnswers: string[]
  trimEdges?: boolean
  ignoreCase?: boolean
  collapseSpaces?: boolean
}

export type Question = SingleChoiceQuestion | TrueFalseQuestion | ShortAnswerQuestion

export interface Requirement {
  code: string
  title: string
  waveGroup: number
  order: number
  questions: Question[]
}

export type SetStatus = 'draft' | 'synthetic' | 'approved'

export interface QuestionSet {
  schemaVersion: 1
  code: string
  rewardScopeId: string
  title: string
  subject: 'python'
  grade: number
  version: number
  passThreshold: number
  waveGroupSizes: number[]
  mandatoryRequirementCodes: string[]
  status: SetStatus
  approval?: { approvedBy: string; approvedAt: string }
  requirements: Requirement[]
}

/** Mã lỗi dùng chung với tools/content/validate.py và content-import (CONTENT_INVALID.details.errors[].code). */
export const CONTENT_ERROR_CODES = [
  'SCHEMA',
  'APPROVAL_MISSING',
  'NOT_NFC',
  'DUPLICATE_CODE',
  'ORIGINAL_COUNT',
  'TOO_FEW_VARIANTS',
  'EMPTY_EXPLANATION',
  'OPTION_COUNT',
  'OPTION_ID',
  'CORRECT_OPTION',
  'DUPLICATE_OPTION_TEXT',
  'EMPTY_ACCEPTED',
  'WAVE_GROUP_SIZE',
  'THRESHOLD_RANGE',
  'MANDATORY_UNKNOWN',
  'ORDER',
] as const

export type ContentErrorCode = (typeof CONTENT_ERROR_CODES)[number]

export interface ContentIssue {
  path: string
  code: ContentErrorCode
  message: string
}
