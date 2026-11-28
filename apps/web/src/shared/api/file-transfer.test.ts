import { describe, expect, it } from 'vitest'
import { errorsToCsv } from './file-transfer'

describe('errorsToCsv', () => {
  it('tạo CSV có BOM, tiêu đề và thoát dấu ngoặc kép', async () => {
    const blob = errorsToCsv([{ row: 3, column: 'Mã', message: 'Trùng "NV1"' }])
    // Blob.text() tự bỏ BOM khi giải mã → kiểm tra trên byte gốc (EF BB BF)
    expect([...new Uint8Array(await blob.arrayBuffer()).slice(0, 3)]).toEqual([0xef, 0xbb, 0xbf])
    const text = await blob.text()
    expect(text).toContain('"Dòng","Cột","Lỗi"')
    expect(text).toContain('"3","Mã","Trùng ""NV1"""')
  })
})
