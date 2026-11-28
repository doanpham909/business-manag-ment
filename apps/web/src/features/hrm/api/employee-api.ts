import type { PagedResult } from '@/shared/api/api-envelope'
import { apiClient } from '@/shared/api/http-client'
import type { ResourceListParams } from '@/shared/components/resource-table'

export type EmploymentStatus = 'Working' | 'Suspended' | 'Left'
export type EmploymentType = 'Official' | 'Seasonal' | 'Contractor'

export const EMPLOYMENT_STATUS_LABELS: Record<EmploymentStatus, string> = {
  Working: 'Đang làm việc',
  Suspended: 'Tạm nghỉ',
  Left: 'Nghỉ việc'
}

export const EMPLOYMENT_TYPE_OPTIONS: { value: EmploymentType; label: string }[] = [
  { value: 'Official', label: 'Chính thức' },
  { value: 'Seasonal', label: 'Thời vụ' },
  { value: 'Contractor', label: 'Khoán' }
]

export interface EmployeeListItem {
  id: string
  code: string
  fullName: string
  phone?: string | null
  email?: string | null
  employmentType: EmploymentType
  status?: EmploymentStatus | null
  departmentName?: string | null
  positionName?: string | null
}

export interface EmployeeProfileInput {
  fullName: string
  dateOfBirth?: string | null
  gender?: string | null
  phone?: string | null
  email?: string | null
  address?: string | null
  employmentType: EmploymentType
  identityNumber?: string | null
  personalTaxCode?: string | null
  insuranceNumber?: string | null
  bankCode?: string | null
  bankAccountNumber?: string | null
}

export interface EmployeeAssignment {
  id: string
  departmentId: string
  departmentName?: string | null
  positionId?: string | null
  positionName?: string | null
  projectId?: string | null
  effectiveFrom: string
  effectiveTo?: string | null
}

export interface EmployeeDetail extends EmployeeProfileInput {
  id: string
  code: string
  status?: EmploymentStatus | null
  canViewSensitive: boolean
  assignments: EmployeeAssignment[]
  statusHistory: { id: string; status: EmploymentStatus; effectiveFrom: string; note?: string | null }[]
  version: number
}

export interface AssignmentInput {
  departmentId: string
  positionId?: string | null
  projectId?: string | null
  effectiveFrom: string
}

export const employeeKeys = { all: ['hrm', 'employees'] as const }

export const employeeApi = {
  list: (params: ResourceListParams & { status?: EmploymentStatus }) =>
    apiClient.get<PagedResult<EmployeeListItem>>('/v1/hrm/employees', { params }),
  get: (id: string) => apiClient.get<EmployeeDetail>(`/v1/hrm/employees/${id}`),
  create: (body: EmployeeProfileInput & AssignmentInput & { code: string }) =>
    apiClient.post<string>('/v1/hrm/employees', body),
  update: (id: string, body: EmployeeProfileInput & { version: number }) =>
    apiClient.put<void>(`/v1/hrm/employees/${id}`, body),
  assign: (id: string, body: AssignmentInput) => apiClient.post<void>(`/v1/hrm/employees/${id}/assignments`, body),
  changeStatus: (id: string, body: { status: EmploymentStatus; effectiveFrom: string; note?: string | null }) =>
    apiClient.post<void>(`/v1/hrm/employees/${id}/status`, body),
  remove: (id: string) => apiClient.delete<void>(`/v1/hrm/employees/${id}`)
}
