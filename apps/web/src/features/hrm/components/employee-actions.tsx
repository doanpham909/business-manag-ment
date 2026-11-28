import { DefaultButtonComponent } from '@systemvci/shared-ui'
import { useQueryClient } from '@tanstack/react-query'
import { ArrowRightLeft, UserCog } from 'lucide-react'
import { useState } from 'react'
import * as Yup from 'yup'
import { useDepartmentOptions, usePositionOptions, useProjectOptions } from '@/shared/api/option-queries'
import { FormDrawer } from '@/shared/components/form-drawer'
import {
  EMPLOYMENT_STATUS_LABELS,
  employeeApi,
  employeeKeys,
  type EmployeeDetail,
  type EmploymentStatus
} from '../api/employee-api'

const assignSchema = Yup.object({
  departmentId: Yup.string().nullable().required('Vui lòng chọn đơn vị.'),
  effectiveFrom: Yup.string().nullable().required('Vui lòng chọn ngày hiệu lực.')
})

const statusSchema = Yup.object({
  status: Yup.string().nullable().required('Vui lòng chọn trạng thái.'),
  effectiveFrom: Yup.string().nullable().required('Vui lòng chọn ngày hiệu lực.'),
  note: Yup.string().nullable().max(500, 'Tối đa 500 ký tự.')
})

/** Điều chuyển (phân công mới có ngày hiệu lực) và đổi trạng thái làm việc của một nhân viên. */
export function EmployeeActions({ employee }: { employee: EmployeeDetail }) {
  const queryClient = useQueryClient()
  const departments = useDepartmentOptions()
  const positions = usePositionOptions()
  const projects = useProjectOptions()
  const [open, setOpen] = useState<'assign' | 'status' | null>(null)
  const refresh = () => queryClient.invalidateQueries({ queryKey: employeeKeys.all })

  const statusOptions = (Object.keys(EMPLOYMENT_STATUS_LABELS) as EmploymentStatus[])
    .filter((s) => s !== employee.statusHistory[0]?.status)
    .map((value) => ({ value, label: EMPLOYMENT_STATUS_LABELS[value] }))

  return (
    <>
      <DefaultButtonComponent icon={<ArrowRightLeft size={16} />} onClick={() => setOpen('assign')}>
        Điều chuyển
      </DefaultButtonComponent>
      <DefaultButtonComponent icon={<UserCog size={16} />} onClick={() => setOpen('status')}>
        Đổi trạng thái
      </DefaultButtonComponent>

      <FormDrawer
        open={open === 'assign'}
        title='Điều chuyển / phân công mới'
        initialValues={
          { departmentId: null, positionId: null, projectId: null, effectiveFrom: null } as Record<
            string,
            string | null
          >
        }
        validationSchema={assignSchema}
        fields={[
          { name: 'departmentId', label: 'Đơn vị', type: 'select', required: true, options: departments },
          { name: 'positionId', label: 'Vị trí / chức danh', type: 'select', options: positions },
          { name: 'projectId', label: 'Dự án', type: 'select', options: projects },
          { name: 'effectiveFrom', label: 'Ngày hiệu lực', type: 'date', required: true }
        ]}
        successMessage='Đã tạo phân công mới. Phân công cũ kết thúc vào ngày liền trước.'
        onClose={() => setOpen(null)}
        onSubmit={async (v) => {
          await employeeApi.assign(employee.id, {
            departmentId: v.departmentId!,
            positionId: v.positionId,
            projectId: v.projectId,
            effectiveFrom: v.effectiveFrom!
          })
          await refresh()
        }}
      />

      <FormDrawer
        open={open === 'status'}
        title='Đổi trạng thái làm việc'
        initialValues={{ status: null, effectiveFrom: null, note: '' } as Record<string, string | null>}
        validationSchema={statusSchema}
        fields={[
          { name: 'status', label: 'Trạng thái mới', type: 'select', required: true, options: statusOptions },
          { name: 'effectiveFrom', label: 'Từ ngày', type: 'date', required: true },
          { name: 'note', label: 'Ghi chú', type: 'textarea' }
        ]}
        successMessage='Đã đổi trạng thái. Nghỉ việc: tài khoản liên kết tự khóa từ ngày hiệu lực.'
        onClose={() => setOpen(null)}
        onSubmit={async (v) => {
          await employeeApi.changeStatus(employee.id, {
            status: v.status as EmploymentStatus,
            effectiveFrom: v.effectiveFrom!,
            note: v.note || null
          })
          await refresh()
        }}
      />
    </>
  )
}
