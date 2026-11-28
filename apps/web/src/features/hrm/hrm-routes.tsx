import { Users } from 'lucide-react'
import { ROUTE_PATHS } from '@/shared/constants/route-paths'
import type { AppRoute } from '@/shared/types/app-route'

/** Route của module Tổ chức – Nhân sự — được gom vào app/router/route-config.ts. */
export const hrmRoutes: AppRoute[] = [
  {
    path: ROUTE_PATHS.hrm,
    title: 'Tổ chức – Nhân sự',
    icon: <Users size={18} />,
    children: [
      {
        path: ROUTE_PATHS.hrmDepartments,
        title: 'Cơ cấu tổ chức',
        permission: 'hrm.department.view',
        page: () => import('./pages/department-page')
      },
      {
        path: ROUTE_PATHS.hrmEmployees,
        title: 'Nhân viên',
        permission: 'hrm.employee.view',
        page: () => import('./pages/employee-list-page'),
        children: [
          {
            path: ROUTE_PATHS.hrmEmployeeNew,
            title: 'Thêm nhân viên',
            hideInMenu: true,
            permission: 'hrm.employee.create',
            page: () => import('./pages/employee-form-page')
          },
          {
            path: ROUTE_PATHS.hrmEmployeeEdit,
            title: 'Sửa hồ sơ',
            hideInMenu: true,
            permission: 'hrm.employee.update',
            page: () => import('./pages/employee-form-page')
          },
          {
            path: ROUTE_PATHS.hrmEmployeeDetail,
            title: 'Chi tiết nhân viên',
            hideInMenu: true,
            page: () => import('./pages/employee-detail-page')
          }
        ]
      },
      {
        path: ROUTE_PATHS.hrmPositions,
        title: 'Vị trí và chức danh',
        permission: 'hrm.position.view',
        page: () => import('./pages/position-list-page')
      }
    ]
  }
]
