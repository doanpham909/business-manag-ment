import {
  ButtonComponent,
  PrimaryButtonComponent,
  StatusTagComponent,
  type ConfigurableColumn
} from '@systemvci/shared-ui'
import { useQueryClient } from '@tanstack/react-query'
import { Pencil, Plus, Trash2 } from 'lucide-react'
import { useState } from 'react'
import * as Yup from 'yup'
import type { PagedResult } from '@/shared/api/api-envelope'
import { apiClient } from '@/shared/api/http-client'
import { usePermission } from '@/shared/auth/auth-store'
import { ConfirmAction } from '@/shared/components/confirm-action'
import { FormDrawer } from '@/shared/components/form-drawer'
import { ImportExportButtons } from '@/shared/components/import-export-buttons'
import { PageContainer } from '@/shared/components/page-container'
import { ResourceTable, type ResourceListParams } from '@/shared/components/resource-table'

interface Position {
  id: string
  code: string
  name: string
  description?: string | null
  isActive: boolean
  version: number
}

const keys = ['hrm', 'positions'] as const
const BASE = '/v1/hrm/positions'
const schema = Yup.object({
  code: Yup.string().trim().required('Vui lòng nhập mã vị trí.').max(50, 'Tối đa 50 ký tự.'),
  name: Yup.string().trim().required('Vui lòng nhập tên vị trí.').max(255, 'Tối đa 255 ký tự.'),
  description: Yup.string().nullable().max(1000, 'Tối đa 1000 ký tự.')
})
const emptyForm = { code: '', name: '', description: '' }

const columns: ConfigurableColumn<Position>[] = [
  { title: 'Mã', dataIndex: 'code', width: 140 },
  { title: 'Tên vị trí / chức danh', dataIndex: 'name' },
  { title: 'Mô tả', dataIndex: 'description' },
  {
    title: 'Trạng thái',
    dataIndex: 'isActive',
    width: 150,
    render: (active: boolean) => (
      <StatusTagComponent
        status={active ? 'on' : 'off'}
        label={active ? 'Đang sử dụng' : 'Ngừng sử dụng'}
        colorMap={{ on: 'green', off: 'gray' }}
      />
    )
  }
]

/** HRM-03: vị trí / chức danh dùng chung cả tập đoàn. */
export default function PositionListPage() {
  const queryClient = useQueryClient()
  const canCreate = usePermission('hrm.position.create')
  const canUpdate = usePermission('hrm.position.update')
  const canDelete = usePermission('hrm.position.delete')
  const [editing, setEditing] = useState<Position | 'new' | null>(null)
  const current = editing && editing !== 'new' ? editing : null
  const refresh = () => queryClient.invalidateQueries({ queryKey: keys })

  return (
    <PageContainer
      title='Vị trí và chức danh'
      subtitle='Dùng chung cho mọi công ty'
      actions={
        <div className='flex flex-wrap gap-2'>
          <ImportExportButtons
            basePath={BASE}
            fileName='vi-tri'
            canImport={usePermission('hrm.position.import')}
            canExport={usePermission('hrm.position.export')}
            onImported={refresh}
          />
          {canCreate && (
            <PrimaryButtonComponent icon={<Plus size={16} />} onClick={() => setEditing('new')}>
              Thêm vị trí
            </PrimaryButtonComponent>
          )}
        </div>
      }
    >
      <ResourceTable
        queryKey={keys}
        fetchPage={(params: ResourceListParams) => apiClient.get<PagedResult<Position>>(BASE, { params })}
        columns={columns}
        actionColumn={{
          width: 260,
          render: (p) => (
            <div className='flex items-center gap-1'>
              {canUpdate && (
                <>
                  <ButtonComponent type='link' size='small' icon={<Pencil size={14} />} onClick={() => setEditing(p)}>
                    Sửa
                  </ButtonComponent>
                  <ConfirmAction
                    label={p.isActive ? 'Ngừng sử dụng' : 'Sử dụng lại'}
                    title={`${p.isActive ? 'Ngừng sử dụng' : 'Sử dụng lại'} "${p.name}"?`}
                    onConfirm={async () => {
                      await apiClient.post(`${BASE}/${p.id}/active`, { isActive: !p.isActive })
                      await refresh()
                    }}
                  />
                </>
              )}
              {canDelete && (
                <ConfirmAction
                  label='Xóa'
                  icon={<Trash2 size={14} />}
                  title={`Xóa vị trí "${p.name}"?`}
                  content='Vị trí đã gán cho nhân viên chỉ ngừng sử dụng được, không xóa được.'
                  danger
                  confirmLabel='Xóa'
                  onConfirm={async () => {
                    await apiClient.delete(`${BASE}/${p.id}`)
                    await refresh()
                  }}
                />
              )}
            </div>
          )
        }}
      />
      <FormDrawer
        open={editing !== null}
        title={current ? `Sửa ${current.name}` : 'Thêm vị trí / chức danh'}
        initialValues={current ? { ...emptyForm, ...current, description: current.description ?? '' } : emptyForm}
        validationSchema={schema}
        fields={[
          { name: 'code', label: 'Mã', required: true, disabled: !!current },
          { name: 'name', label: 'Tên', required: true },
          { name: 'description', label: 'Mô tả', type: 'textarea' }
        ]}
        onClose={() => setEditing(null)}
        onSubmit={async ({ code, name, description }) => {
          const body = { name, description: description || null }
          if (current) await apiClient.put(`${BASE}/${current.id}`, { ...body, version: current.version })
          else await apiClient.post(BASE, { ...body, code })
          await refresh()
        }}
      />
    </PageContainer>
  )
}
