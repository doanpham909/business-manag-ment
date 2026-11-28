import * as Yup from 'yup'
import type { EmploymentType } from '../api/employee-api'

export interface EmployeeFormValues {
  code: string
  fullName: string
  dateOfBirth: string | null
  gender: string | null
  phone: string
  email: string
  address: string
  employmentType: EmploymentType
  identityNumber: string
  personalTaxCode: string
  insuranceNumber: string
  bankCode: string | null
  bankAccountNumber: string
  departmentId: string | null
  positionId: string | null
  projectId: string | null
  effectiveFrom: string | null
}

export const emptyEmployeeForm: EmployeeFormValues = {
  code: '',
  fullName: '',
  dateOfBirth: null,
  gender: null,
  phone: '',
  email: '',
  address: '',
  employmentType: 'Official',
  identityNumber: '',
  personalTaxCode: '',
  insuranceNumber: '',
  bankCode: null,
  bankAccountNumber: '',
  departmentId: null,
  positionId: null,
  projectId: null,
  effectiveFrom: null
}

const base = {
  fullName: Yup.string().trim().required('Vui lòng nhập họ tên.').max(200, 'Tối đa 200 ký tự.'),
  email: Yup.string().nullable().email('Email không đúng định dạng.'),
  phone: Yup.string().nullable().max(20, 'Tối đa 20 ký tự.'),
  identityNumber: Yup.string().nullable().max(20, 'Tối đa 20 ký tự.'),
  bankAccountNumber: Yup.string().nullable().max(50, 'Tối đa 50 ký tự.')
}

export const employeeEditSchema = Yup.object(base)

export const employeeCreateSchema = Yup.object({
  ...base,
  code: Yup.string().trim().required('Vui lòng nhập mã nhân viên.').max(50, 'Tối đa 50 ký tự.'),
  departmentId: Yup.string().nullable().required('Vui lòng chọn đơn vị.'),
  effectiveFrom: Yup.string().nullable().required('Vui lòng chọn ngày hiệu lực.')
})

/** Chuỗi rỗng → null trước khi gửi API. */
export const blankToNull = (value: string | null | undefined) => (value ? value : null)
