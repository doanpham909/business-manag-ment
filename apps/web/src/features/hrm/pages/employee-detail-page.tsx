import {
  DefaultButtonComponent,
  PageHeaderComponent,
  SkeletonFormComponent,
  StatusTagComponent,
  TableComponent,
  TabsComponent
} from '@systemvci/shared-ui'
import { useQuery } from '@tanstack/react-query'
import { Descriptions } from 'antd'
import { Pencil } from 'lucide-react'
import { useNavigate, useParams } from 'react-router'
import { ApiError } from '@/shared/api/api-error'
import { usePermission } from '@/shared/auth/auth-store'
import { AttachmentPanel } from '@/shared/components/attachment-panel'
import { ErrorState } from '@/shared/components/error-state'
import { ROUTE_PATHS } from '@/shared/constants/route-paths'
import { formatDate } from '@/shared/utils/format-date'
import { EMPLOYMENT_STATUS_LABELS, EMPLOYMENT_TYPE_OPTIONS, employeeApi, employeeKeys } from '../api/employee-api'
import { EmployeeActions } from '../components/employee-actions'

const date = (value?: string | null) => (value ? formatDate(value) : '—')
const hidden = (value: string | null | undefined, canView: boolean) => (canView ? (value ?? '—') : '••••••')

/** HRM-02: chi tiết hồ sơ — thông tin chung, phân công, lịch sử trạng thái, tệp đính kèm. */
export default function EmployeeDetailPage() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const canUpdate = usePermission('hrm.employee.update')
  const query = useQuery({ queryKey: [...employeeKeys.all, 'detail', id], queryFn: () => employeeApi.get(id) })

  if (query.isError)
    return (
      <ErrorState
        message={query.error instanceof ApiError ? query.error.message : 'Vui lòng thử lại.'}
        onRetry={() => void query.refetch()}
      />
    )
  if (!query.data) return <SkeletonFormComponent fields={8} columns={2} />
  const e = query.data

  return (
    <div className='flex flex-col gap-4'>
      <PageHeaderComponent
        title={`${e.code} - ${e.fullName}`}
        onBack={() => navigate(ROUTE_PATHS.hrmEmployees)}
        tags={
          e.status && (
            <StatusTagComponent
              status={e.status}
              label={EMPLOYMENT_STATUS_LABELS[e.status]}
              colorMap={{ Working: 'green', Suspended: 'orange', Left: 'gray' }}
            />
          )
        }
        actions={
          canUpdate && (
            <div className='flex flex-wrap gap-2'>
              <EmployeeActions employee={e} />
              <DefaultButtonComponent
                icon={<Pencil size={16} />}
                onClick={() => navigate(ROUTE_PATHS.hrmEmployeeEdit.replace(':id', e.id))}
              >
                Sửa hồ sơ
              </DefaultButtonComponent>
            </div>
          )
        }
      />
      <div className='rounded-xl border border-solid border-divider bg-bg-card p-6'>
        <TabsComponent
          items={[
            {
              key: 'info',
              label: 'Thông tin chung',
              children: (
                <Descriptions bordered size='small' column={{ xs: 1, md: 2 }}>
                  <Descriptions.Item label='Ngày sinh'>{date(e.dateOfBirth)}</Descriptions.Item>
                  <Descriptions.Item label='Giới tính'>{e.gender ?? '—'}</Descriptions.Item>
                  <Descriptions.Item label='Loại nhân sự'>
                    {EMPLOYMENT_TYPE_OPTIONS.find((o) => o.value === e.employmentType)?.label}
                  </Descriptions.Item>
                  <Descriptions.Item label='Điện thoại'>{e.phone ?? '—'}</Descriptions.Item>
                  <Descriptions.Item label='Email'>{e.email ?? '—'}</Descriptions.Item>
                  <Descriptions.Item label='Địa chỉ'>{e.address ?? '—'}</Descriptions.Item>
                  <Descriptions.Item label='Số định danh'>
                    {hidden(e.identityNumber, e.canViewSensitive)}
                  </Descriptions.Item>
                  <Descriptions.Item label='Mã số thuế cá nhân'>
                    {hidden(e.personalTaxCode, e.canViewSensitive)}
                  </Descriptions.Item>
                  <Descriptions.Item label='Số sổ bảo hiểm'>
                    {hidden(e.insuranceNumber, e.canViewSensitive)}
                  </Descriptions.Item>
                  <Descriptions.Item label='Tài khoản nhận lương'>
                    {e.canViewSensitive
                      ? `${e.bankAccountNumber ?? '—'} ${e.bankCode ? `(${e.bankCode})` : ''}`
                      : '••••••'}
                  </Descriptions.Item>
                </Descriptions>
              )
            },
            {
              key: 'assignments',
              label: 'Phân công',
              children: (
                <TableComponent
                  rowKey='id'
                  pagination={false}
                  dataSource={e.assignments}
                  columns={[
                    { title: 'Đơn vị', dataIndex: 'departmentName' },
                    { title: 'Vị trí', dataIndex: 'positionName' },
                    { title: 'Từ ngày', dataIndex: 'effectiveFrom', width: 120, render: date },
                    { title: 'Đến ngày', dataIndex: 'effectiveTo', width: 120, render: date }
                  ]}
                />
              )
            },
            {
              key: 'status',
              label: 'Lịch sử trạng thái',
              children: (
                <TableComponent
                  rowKey='id'
                  pagination={false}
                  dataSource={e.statusHistory}
                  columns={[
                    {
                      title: 'Trạng thái',
                      dataIndex: 'status',
                      render: (s: keyof typeof EMPLOYMENT_STATUS_LABELS) => EMPLOYMENT_STATUS_LABELS[s]
                    },
                    { title: 'Từ ngày', dataIndex: 'effectiveFrom', width: 140, render: date },
                    { title: 'Ghi chú', dataIndex: 'note' }
                  ]}
                />
              )
            },
            {
              key: 'files',
              label: 'Tệp đính kèm',
              children: <AttachmentPanel ownerType='employee' ownerId={e.id} canEdit={canUpdate} />
            }
          ]}
        />
      </div>
    </div>
  )
}
