import {
  ButtonComponent,
  EmptyStateComponent,
  SkeletonTableComponent,
  showStaticNotification
} from '@systemvci/shared-ui'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { List, Upload } from 'antd'
import { Download, Paperclip, Trash2, Upload as UploadIcon } from 'lucide-react'
import { useState } from 'react'
import { ApiError } from '@/shared/api/api-error'
import { downloadFile } from '@/shared/api/file-transfer'
import { apiClient } from '@/shared/api/http-client'
import { formatDateTime } from '@/shared/utils/format-date'
import { ConfirmAction } from './confirm-action'

interface Attachment {
  id: string
  fileName: string
  size: number
  createdAt: string
}

interface AttachmentPanelProps {
  ownerType: string
  ownerId: string
  canEdit: boolean
}

const formatSize = (bytes: number) =>
  bytes < 1024 * 1024 ? `${Math.ceil(bytes / 1024)} KB` : `${(bytes / 1024 / 1024).toFixed(1)} MB`

/** Tệp đính kèm của một bản ghi (CMN-05): tải lên, tải xuống, xóa. Backend kiểm tra quyền theo bản ghi chủ. */
export function AttachmentPanel({ ownerType, ownerId, canEdit }: AttachmentPanelProps) {
  const queryClient = useQueryClient()
  const queryKey = ['attachments', ownerType, ownerId]
  const query = useQuery({
    queryKey,
    queryFn: () => apiClient.get<Attachment[]>('/v1/attachments', { params: { ownerType, ownerId } })
  })
  const [uploading, setUploading] = useState(false)
  const refresh = () => queryClient.invalidateQueries({ queryKey })

  const upload = async (file: File) => {
    setUploading(true)
    try {
      const form = new FormData()
      form.append('file', file)
      await apiClient.post('/v1/attachments', form, {
        params: { ownerType, ownerId },
        headers: { 'Content-Type': 'multipart/form-data' }
      })
      await refresh()
    } catch (error) {
      showStaticNotification({
        variant: 'danger',
        message: error instanceof ApiError ? error.message : 'Không tải lên được.'
      })
    } finally {
      setUploading(false)
    }
  }

  return (
    <div className='flex flex-col gap-3'>
      {canEdit && (
        <Upload showUploadList={false} beforeUpload={(file) => (void upload(file), false)}>
          <ButtonComponent icon={<UploadIcon size={16} />} loading={uploading}>
            Tải tệp lên (tối đa 20 MB)
          </ButtonComponent>
        </Upload>
      )}
      {query.isPending && <SkeletonTableComponent />}
      {query.isSuccess && query.data.length === 0 && <EmptyStateComponent description='Chưa có tệp đính kèm.' />}
      {query.isSuccess && query.data.length > 0 && (
        <List
          bordered
          dataSource={query.data}
          renderItem={(file) => (
            <List.Item
              actions={[
                <ButtonComponent
                  key='download'
                  type='link'
                  size='small'
                  icon={<Download size={14} />}
                  onClick={() => void downloadFile(`/v1/attachments/${file.id}/download`, file.fileName)}
                >
                  Tải xuống
                </ButtonComponent>,
                ...(canEdit
                  ? [
                      <ConfirmAction
                        key='delete'
                        label='Xóa'
                        icon={<Trash2 size={14} />}
                        title={`Xóa tệp ${file.fileName}?`}
                        danger
                        confirmLabel='Xóa'
                        successMessage='Đã xóa tệp.'
                        onConfirm={async () => {
                          await apiClient.delete(`/v1/attachments/${file.id}`)
                          await refresh()
                        }}
                      />
                    ]
                  : [])
              ]}
            >
              <List.Item.Meta
                avatar={<Paperclip size={18} />}
                title={file.fileName}
                description={`${formatSize(file.size)} · ${formatDateTime(file.createdAt)}`}
              />
            </List.Item>
          )}
        />
      )}
    </div>
  )
}
