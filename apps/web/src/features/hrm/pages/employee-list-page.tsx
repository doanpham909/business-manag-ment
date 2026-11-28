import {
  ButtonComponent,
  PrimaryButtonComponent,
  SelectComponent,
  StatusTagComponent,
  type ConfigurableColumn
} from '@systemvci/shared-ui'
import { useQueryClient } from '@tanstack/react-query'
import { Eye, Plus } from 'lucide-react'
import { useState } from 'react'
import { useNavigate } from 'react-router'
import { usePermission } from '@/shared/auth/auth-store'
import { ImportExportButtons } from '@/shared/components/import-export-buttons'
import { PageContainer } from '@/shared/components/page-container'
import { ResourceTable } from '@/shared/components/resource-table'
import { ROUTE_PATHS } from '@/shared/constants/route-paths'
import {
  EMPLOYMENT_STATUS_LABELS,
  EMPLOYMENT_TYPE_OPTIONS,
  employeeApi,
  employeeKeys,
  type EmployeeListItem,
  type EmploymentStatus
} from '../api/employee-api'

const STATUS_COLORS = { Working: 'green', Suspended: 'orange', Left: 'gray' }

const columns: ConfigurableColumn<EmployeeListItem>[] = [
  { title: 'Mã', dataIndex: 'code', width: 120 },
  { title: 'Họ tên', dataIndex: 'fullName' },
  { title: 'Đơn vị', dataIndex: 'departmentName' },
  { title: 'Vị trí', dataIndex: 'positionName' },
  {
    title: 'Loại',
    dataIndex: 'employmentType',
    width: 120,
    render: (type: string) => EMPLOYMENT_TYPE_OPTIONS.find((o) => o.value === type)?.label
  },
  { title: 'Điện thoại', dataIndex: 'phone', width: 130 },
  {
    title: 'Trạng thái',
    dataIndex: 'status',
    width: 140,
    render: (status: EmploymentStatus | null) =>
      status && <StatusTagComponent status={status} label={EMPLOYMENT_STATUS_LABELS[status]} colorMap={STATUS_COLORS} />
  }
]

/** HRM-02: danh sách nhân viên trong phạm vi dữ liệu của người dùng. */
export default function EmployeeListPage() {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const canCreate = usePermission('hrm.employee.create')
  const [status, setStatus] = useState<EmploymentStatus | undefined>('Working')

  return (
    <PageContainer
      title='Nhân viên'
      actions={
        <div className='flex flex-wrap gap-2'>
          <ImportExportButtons
            basePath='/v1/hrm/employees'
            fileName='nhan-vien'
            hasTemplate
            canImport={usePermission('hrm.employee.import')}
            canExport={usePermission('hrm.employee.export')}
            onImported={() => queryClient.invalidateQueries({ queryKey: employeeKeys.all })}
          />
          {canCreate && (
            <PrimaryButtonComponent icon={<Plus size={16} />} onClick={() => navigate(ROUTE_PATHS.hrmEmployeeNew)}>
              Thêm nhân viên
            </PrimaryButtonComponent>
          )}
        </div>
      }
    >
      <ResourceTable
        key={status ?? 'all'}
        queryKey={[...employeeKeys.all, status ?? 'all']}
        fetchPage={(params) => employeeApi.list({ ...params, status })}
        columns={columns}
        searchPlaceholder='Tìm theo mã hoặc họ tên'
        filters={
          <SelectComponent
            aria-label='Trạng thái làm việc'
            className='w-48'
            placeholder='Mọi trạng thái'
            options={[
              { value: 'all', label: 'Mọi trạng thái' },
              ...Object.entries(EMPLOYMENT_STATUS_LABELS).map(([value, label]) => ({ value, label }))
            ]}
            value={status ?? 'all'}
            onChange={(next) => setStatus(next === 'all' ? undefined : (next as EmploymentStatus))}
          />
        }
        actionColumn={{
          width: 110,
          render: (employee) => (
            <ButtonComponent
              type='link'
              size='small'
              icon={<Eye size={14} />}
              onClick={() => navigate(ROUTE_PATHS.hrmEmployeeDetail.replace(':id', employee.id))}
            >
              Xem
            </ButtonComponent>
          )
        }}
      />
    </PageContainer>
  )
}
