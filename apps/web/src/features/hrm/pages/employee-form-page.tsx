import {
  DefaultButtonComponent,
  FormikErrorMessage,
  PrimaryButtonComponent,
  SkeletonFormComponent,
  showStaticNotification
} from '@systemvci/shared-ui'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Card } from 'antd'
import { Form, Formik } from 'formik'
import { useNavigate, useParams } from 'react-router'
import { applyApiError } from '@/shared/api/apply-api-error'
import {
  useCatalogOptions,
  useDepartmentOptions,
  usePositionOptions,
  useProjectOptions
} from '@/shared/api/option-queries'
import { FormFieldControl, type FormField } from '@/shared/components/form-field-control'
import { PageContainer } from '@/shared/components/page-container'
import { ROUTE_PATHS } from '@/shared/constants/route-paths'
import { EMPLOYMENT_TYPE_OPTIONS, employeeApi, employeeKeys } from '../api/employee-api'
import {
  blankToNull,
  emptyEmployeeForm,
  employeeCreateSchema,
  employeeEditSchema,
  type EmployeeFormValues
} from '../schemas/employee-schema'

/** Tạo / sửa hồ sơ nhân viên (form dài → trang riêng theo design-system). Phân công ban đầu chỉ có khi tạo mới. */
export default function EmployeeFormPage() {
  const { id } = useParams()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const banks = useCatalogOptions('bank')
  const departments = useDepartmentOptions()
  const positions = usePositionOptions()
  const projects = useProjectOptions()
  const detail = useQuery({
    queryKey: [...employeeKeys.all, 'detail', id],
    queryFn: () => employeeApi.get(id!),
    enabled: !!id
  })

  if (id && !detail.data) return <SkeletonFormComponent fields={8} columns={2} />
  const editing = detail.data
  const sensitiveLocked = !!editing && !editing.canViewSensitive

  const sections: { title: string; fields: FormField[] }[] = [
    {
      title: 'Thông tin chung',
      fields: [
        { name: 'code', label: 'Mã nhân viên', required: true, disabled: !!editing },
        { name: 'fullName', label: 'Họ tên', required: true },
        { name: 'dateOfBirth', label: 'Ngày sinh', type: 'date' },
        {
          name: 'gender',
          label: 'Giới tính',
          type: 'select',
          options: [
            { value: 'Nam', label: 'Nam' },
            { value: 'Nữ', label: 'Nữ' }
          ]
        },
        {
          name: 'employmentType',
          label: 'Loại nhân sự',
          type: 'select',
          required: true,
          options: EMPLOYMENT_TYPE_OPTIONS
        },
        { name: 'phone', label: 'Điện thoại' },
        { name: 'email', label: 'Email' },
        { name: 'address', label: 'Địa chỉ' }
      ]
    },
    {
      title: sensitiveLocked ? 'Thông tin nhạy cảm (bạn không có quyền xem / sửa)' : 'Thông tin nhạy cảm',
      fields: [
        { name: 'identityNumber', label: 'Số định danh', disabled: sensitiveLocked },
        { name: 'personalTaxCode', label: 'Mã số thuế cá nhân', disabled: sensitiveLocked },
        { name: 'insuranceNumber', label: 'Số sổ bảo hiểm', disabled: sensitiveLocked },
        { name: 'bankCode', label: 'Ngân hàng', type: 'select', options: banks, disabled: sensitiveLocked },
        { name: 'bankAccountNumber', label: 'Số tài khoản', disabled: sensitiveLocked }
      ]
    },
    ...(editing
      ? []
      : [
          {
            title: 'Phân công ban đầu',
            fields: [
              { name: 'departmentId', label: 'Đơn vị', type: 'select' as const, required: true, options: departments },
              { name: 'positionId', label: 'Vị trí / chức danh', type: 'select' as const, options: positions },
              { name: 'projectId', label: 'Dự án', type: 'select' as const, options: projects },
              { name: 'effectiveFrom', label: 'Ngày hiệu lực', type: 'date' as const, required: true }
            ]
          }
        ])
  ]

  const initialValues: EmployeeFormValues = editing
    ? (Object.fromEntries(
        Object.entries({ ...emptyEmployeeForm, ...editing }).map(([k, v]) => [
          k,
          v ?? (k in emptyEmployeeForm ? emptyEmployeeForm[k as keyof EmployeeFormValues] : v)
        ])
      ) as unknown as EmployeeFormValues)
    : emptyEmployeeForm

  const back = () =>
    navigate(editing ? ROUTE_PATHS.hrmEmployeeDetail.replace(':id', editing.id) : ROUTE_PATHS.hrmEmployees)

  return (
    <PageContainer title={editing ? `Sửa hồ sơ ${editing.code}` : 'Thêm nhân viên'}>
      <Formik
        initialValues={initialValues}
        validationSchema={editing ? employeeEditSchema : employeeCreateSchema}
        onSubmit={async (v, helpers) => {
          const profile = {
            fullName: v.fullName,
            dateOfBirth: v.dateOfBirth,
            gender: v.gender,
            phone: blankToNull(v.phone),
            email: blankToNull(v.email),
            address: blankToNull(v.address),
            employmentType: v.employmentType,
            identityNumber: blankToNull(v.identityNumber),
            personalTaxCode: blankToNull(v.personalTaxCode),
            insuranceNumber: blankToNull(v.insuranceNumber),
            bankCode: v.bankCode,
            bankAccountNumber: blankToNull(v.bankAccountNumber)
          }
          try {
            if (editing) {
              await employeeApi.update(editing.id, { ...profile, version: editing.version })
            } else {
              const newId = await employeeApi.create({
                ...profile,
                code: v.code,
                departmentId: v.departmentId!,
                positionId: v.positionId,
                projectId: v.projectId,
                effectiveFrom: v.effectiveFrom!
              })
              navigate(ROUTE_PATHS.hrmEmployeeDetail.replace(':id', newId), { replace: true })
            }
            await queryClient.invalidateQueries({ queryKey: employeeKeys.all })
            showStaticNotification({ variant: 'success', message: 'Đã lưu hồ sơ.' })
            if (editing) back()
          } catch (error) {
            applyApiError(error, helpers)
          }
        }}
      >
        {(form) => (
          <Form noValidate className='flex flex-col gap-4'>
            {sections.map((section) => (
              <Card key={section.title} title={section.title} size='small'>
                <div className='grid grid-cols-1 gap-4 md:grid-cols-2'>
                  {section.fields.map((field) => (
                    <div key={field.name}>
                      <FormFieldControl field={field} form={form} />
                      <FormikErrorMessage name={field.name} />
                    </div>
                  ))}
                </div>
              </Card>
            ))}
            <div className='flex justify-end gap-2'>
              <DefaultButtonComponent onClick={back}>Hủy</DefaultButtonComponent>
              <PrimaryButtonComponent htmlType='submit' loading={form.isSubmitting}>
                Lưu
              </PrimaryButtonComponent>
            </div>
          </Form>
        )}
      </Formik>
    </PageContainer>
  )
}
