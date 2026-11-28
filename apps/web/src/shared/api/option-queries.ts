import { useQuery } from '@tanstack/react-query'
import type { PagedResult } from './api-envelope'
import { apiClient } from './http-client'

export interface SelectOption {
  value: string
  label: string
}

interface CatalogItemLite {
  code: string
  name: string
}

/** Lựa chọn từ danh mục dùng chung (giá trị = mã mục), chỉ gồm mục đang sử dụng. */
export function useCatalogOptions(type: string): SelectOption[] {
  const { data } = useQuery({
    queryKey: ['admin', 'catalogs', type, 'options'],
    queryFn: () =>
      apiClient.get<PagedResult<CatalogItemLite>>('/v1/admin/catalogs', {
        params: { type, activeOnly: true, pageIndex: 1, pageSize: 100 }
      })
  })
  return (data?.items ?? []).map((item) => ({ value: item.code, label: item.name }))
}

interface CodeNameLite {
  id: string
  code: string
  name?: string
  fullName?: string
}

const toOptions = (items: CodeNameLite[] = []) =>
  items.map((x) => ({ value: x.id, label: `${x.code} - ${x.name ?? x.fullName ?? ''}` }))

/** Lựa chọn đơn vị đang hoạt động của công ty hiện hành. */
export function useDepartmentOptions(): SelectOption[] {
  const { data } = useQuery({
    queryKey: ['hrm', 'departments', 'options'],
    queryFn: () => apiClient.get<CodeNameLite[]>('/v1/hrm/departments', { params: { activeOnly: true } })
  })
  return toOptions(data)
}

/** Lựa chọn vị trí / chức danh đang sử dụng. */
export function usePositionOptions(): SelectOption[] {
  const { data } = useQuery({
    queryKey: ['hrm', 'positions', 'options'],
    queryFn: () =>
      apiClient.get<PagedResult<CodeNameLite>>('/v1/hrm/positions', { params: { activeOnly: true, pageSize: 100 } })
  })
  return toOptions(data?.items)
}

/** Lựa chọn nhân viên đang làm việc (trong phạm vi dữ liệu của người dùng). */
export function useEmployeeOptions(enabled = true): SelectOption[] {
  const { data } = useQuery({
    queryKey: ['hrm', 'employees', 'options'],
    enabled,
    queryFn: () =>
      apiClient.get<PagedResult<CodeNameLite>>('/v1/hrm/employees', { params: { status: 'Working', pageSize: 100 } })
  })
  return toOptions(data?.items)
}

/** Lựa chọn dự án đang thực hiện (chọn được cho chứng từ / phân công mới). */
export function useProjectOptions(enabled = true): SelectOption[] {
  const { data } = useQuery({
    queryKey: ['projects', 'projects', 'options', 'selectable'],
    enabled,
    queryFn: () =>
      apiClient.get<PagedResult<CodeNameLite>>('/v1/projects/projects', {
        params: { selectableOnly: true, pageSize: 100 }
      })
  })
  return toOptions(data?.items)
}
