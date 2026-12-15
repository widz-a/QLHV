# Hướng dẫn cách dùng

## Tải project
- Bước 1: Mở Visual Studio
- Bước 2: Chọn `Clone a repository`
- Bước 3: Dán `https://github.com/widz-a/QLHV.git` vào ô Repository location
- Bước 4: Bấm `Clone`
- Bước 5: Tạo một file mới tên `appsettings.json`. Sau đó copy toàn bộ dữ liệu của file `appsettings.example.json` rồi chỉnh sửa những thứ cần thiết (Ví dụ: tên server SQL)

## Chỉnh sửa code
Trước khi làm gì phải tạo branch mới: Chọn `git/New Branch`. Sau đó điền tên bất kỳ (VD: meowmeow) và để Based on: origin/master

![meomeo](.github/images/image.png)
<img width="617" height="305" alt="image" src="https://github.com/user-attachments/assets/d4bca0f4-401d-4917-a1b6-67ef2b8860eb" />

### Lấy dữ liệu mới nhất từ GitHub
Trước khi chỉnh sửa code, **nên** lấy dữ liệu mới nhất để sau này không bị xung đột khi merge vào `master` (code chính)
- Bước 1: Chọn `git/Fetch`

<img width="336" height="197" alt="image" src="https://github.com/user-attachments/assets/776f2690-01d0-480c-b8f4-bbab8644d361" />

- Bước 2: Chọn `git/Manage Branches`

![alt text](.github/images/image-1.png)

- Bước 3: Bấm chuột phải vào ô đang chọn như ảnh

![alt text](.github/images/image-2.png)

- Bước 4: Bấm `Merge origin/master into '{Tên branch của m}'`

![alt text](.github/images/image-3.png)

- Bước 5: Bấm `Merge`

Nếu lỗi thì vô Manage Branches, xóa cái branch của m và tạo lại cái mới (như trên)


### Đăng code lên GitHub
- Bước 1: Chọn `git/Commit or Stash`

![alt text](.github/images/image-5.png)

- Bước 2: Nêu mình đã thay đổi những gì

![alt text](.github/images/image-6.png)

- Bước 3: Chọn `git/Push`

![alt text](.github/images/image-4.png)

- Bước 4: Chọn `Create in browser`

![alt text](.github/images/image-7.png)

- Bước 5: Chọn `Create pull request` và đợi t accept
- 
![alt text](.github/images/image-8.png)
