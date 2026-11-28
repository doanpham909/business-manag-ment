import { http } from './http-client'
import { apiClient } from './http-client'

/** Kết quả nhập Excel — khớp `ImportResult` của backend (DEC-021). */
export interface ImportError {
  row: number
  column: string
  message: string
}

export interface ImportResult {
  totalRows: number
  validRows: number
  writtenRows: number
  errors: ImportError[]
}

/** Tải tệp từ API (Excel, đính kèm) rồi cho trình duyệt lưu về máy. */
export async function downloadFile(url: string, fileName: string): Promise<void> {
  const response = await http.get<Blob>(url, { responseType: 'blob' })
  saveBlob(response.data, fileName)
}

export function saveBlob(blob: Blob, fileName: string) {
  const href = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = href
  link.download = fileName
  link.click()
  URL.revokeObjectURL(href)
}

/** Gửi tệp nhập: commit = false chỉ kiểm tra, commit = true ghi các dòng hợp lệ. */
export function uploadImport(url: string, file: File, commit: boolean): Promise<ImportResult> {
  const form = new FormData()
  form.append('file', file)
  return apiClient.post<ImportResult>(url, form, {
    params: { commit },
    headers: { 'Content-Type': 'multipart/form-data' }
  })
}

/** Tệp chi tiết lỗi dạng CSV (Excel mở được; có BOM để giữ tiếng Việt). */
export function errorsToCsv(errors: ImportError[]): Blob {
  const quote = (value: string | number) => `"${String(value).replace(/"/g, '""')}"`
  const lines = [['Dòng', 'Cột', 'Lỗi'], ...errors.map((e) => [e.row, e.column, e.message])].map((cells) =>
    cells.map(quote).join(',')
  )
  return new Blob(['﻿' + lines.join('\r\n')], { type: 'text/csv;charset=utf-8' })
}
