import { DefaultButtonComponent, showStaticNotification } from '@systemvci/shared-ui'
import { Alert, Modal, Upload } from 'antd'
import { Download, FileDown, Upload as UploadIcon } from 'lucide-react'
import { useState } from 'react'
import { ApiError } from '@/shared/api/api-error'
import { downloadFile, errorsToCsv, saveBlob, uploadImport, type ImportResult } from '@/shared/api/file-transfer'

interface ImportExportButtonsProps {
  /** Đường dẫn API gốc, ví dụ `/v1/hrm/employees` (có sẵn /import, /export) */
  basePath: string
  fileName: string
  canImport?: boolean
  canExport?: boolean
  /** Có endpoint tải mẫu `/import-template` */
  hasTemplate?: boolean
  onImported?: () => unknown
}

/**
 * Nhập / xuất Excel theo DEC-021: kiểm tra toàn bộ tệp trước; có dòng lỗi thì người dùng chọn ghi các dòng hợp lệ
 * hoặc huỷ, và tải được tệp chi tiết lỗi.
 */
export function ImportExportButtons({
  basePath,
  fileName,
  canImport,
  canExport,
  hasTemplate,
  onImported
}: ImportExportButtonsProps) {
  const [file, setFile] = useState<File | null>(null)
  const [preview, setPreview] = useState<ImportResult | null>(null)
  const [busy, setBusy] = useState(false)

  const fail = (error: unknown) =>
    showStaticNotification({
      variant: 'danger',
      message: error instanceof ApiError ? error.message : 'Không xử lý được tệp.'
    })

  const check = async (selected: File) => {
    setBusy(true)
    try {
      setFile(selected)
      setPreview(await uploadImport(`${basePath}/import`, selected, false))
    } catch (error) {
      fail(error)
    } finally {
      setBusy(false)
    }
  }

  const commit = async () => {
    if (!file) return
    setBusy(true)
    try {
      const result = await uploadImport(`${basePath}/import`, file, true)
      showStaticNotification({ variant: 'success', message: `Đã ghi ${result.writtenRows} dòng.` })
      setPreview(null)
      await onImported?.()
    } catch (error) {
      fail(error)
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      {canImport && hasTemplate && (
        <DefaultButtonComponent
          icon={<FileDown size={16} />}
          onClick={() => void downloadFile(`${basePath}/import-template`, `mau-${fileName}.xlsx`).catch(fail)}
        >
          Tải mẫu
        </DefaultButtonComponent>
      )}
      {canImport && (
        <Upload accept='.xlsx' showUploadList={false} beforeUpload={(f) => (void check(f), false)}>
          <DefaultButtonComponent icon={<UploadIcon size={16} />} loading={busy && !preview}>
            Nhập Excel
          </DefaultButtonComponent>
        </Upload>
      )}
      {canExport && (
        <DefaultButtonComponent
          icon={<Download size={16} />}
          onClick={() => void downloadFile(`${basePath}/export`, `${fileName}.xlsx`).catch(fail)}
        >
          Xuất Excel
        </DefaultButtonComponent>
      )}

      <Modal
        open={!!preview}
        title='Kết quả kiểm tra tệp'
        onCancel={() => setPreview(null)}
        okText={`Ghi ${preview?.validRows ?? 0} dòng hợp lệ`}
        cancelText='Huỷ, không ghi'
        okButtonProps={{ disabled: !preview?.validRows, loading: busy }}
        onOk={() => void commit()}
      >
        {preview && (
          <div className='flex flex-col gap-3'>
            <Alert
              type={preview.errors.length ? 'warning' : 'success'}
              showIcon
              message={`Tổng ${preview.totalRows} dòng: ${preview.validRows} hợp lệ, ${preview.totalRows - preview.validRows} có lỗi.`}
            />
            {preview.errors.length > 0 && (
              <DefaultButtonComponent
                icon={<Download size={16} />}
                onClick={() => saveBlob(errorsToCsv(preview.errors), `loi-nhap-${fileName}.csv`)}
              >
                Tải chi tiết lỗi
              </DefaultButtonComponent>
            )}
          </div>
        )}
      </Modal>
    </>
  )
}
