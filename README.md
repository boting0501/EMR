🏥病人資訊管理系統 (Patient Information Management System)
這是一個基於 ASP.NET Core MVC 架構開發的醫療資訊管理系統原型。

專案背景與目標
在醫療場域中，病患資料的準確性與隱私保護是核心需求。此專案透過前後端分離的思維，結合資料庫連線技術，實作了一套具備防呆機制、資安防護與醫療稽核路徑的資訊系統。

🚀核心功能與特色
1. 高互動性前端介面 (UI/UX)
非同步操作 (AJAX)：所有查詢、新增、修改動作均透過 AJAX 實作，使用者無需重新整理頁面即可完成操作，大幅提升醫療人員的工作效率。並且採用 Bootstrap 5 框架，確保系統在不同尺寸的裝置（平板或電腦）上皆有良好的操作體驗。

2. 醫療資安與防護 (Security)
隱私保護查詢：針對包含身分證字號等敏感資料的查詢，強制使用 POST 請求，避免敏感資訊留存在網址列或瀏覽器歷史紀錄中。
資料正確性驗證：前端實作台灣身分證字號格式（Regex）驗證，防止無效資料進入系統。
SQL 隱碼攻擊防護：後端資料庫存取全程使用 SqlParameter 參數化查詢，阻絕 SQL Injection 攻擊。

3. 符合醫療規範的資料管理 (Data Management)
軟刪除 (Soft Delete)：為符合醫療稽核與資料完整性規範，系統不進行實體刪除。刪除操作僅會修改資料的啟用狀態（Active 標籤），保留完整的病患歷史軌跡。
資料轉換模式 (DTO/ViewModel)：透過 ViewModel 與 DBModel 的分離，確保資料庫結構不會直接暴露於前端，強化系統層級的安全性。

🛠️ 使用技術 (Tech Stack)
Backend: .NET Core (ASP.NET Core MVC)

Frontend: HTML5, CSS3, JavaScript (jQuery), Bootstrap 5

Database: MS SQL Server (採用 ADO.NET 存取)

📥 如何執行此專案

1. 將此專案 Clone 到本地端：`git clone https://github.com/boting0501/EMR.git`
2. 使用 **Visual Studio*開啟專案。
3. 建立sql server資料庫並連線。
4. 點擊 `Https` 編譯並執行 App。

程式碼位於2024Demo裡的Model、View以及Controller

操作影片: https://youtu.be/8dajhCneC4U
<img width="1802" height="601" alt="螢幕擷取畫面 2026-04-30 013130" src="https://github.com/user-attachments/assets/51c4bd12-80ac-4bb4-bb5d-c952a4f3b9e9" />
<img width="1920" height="1080" alt="螢幕擷取畫面 2026-04-30 013118" src="https://github.com/user-attachments/assets/fd14c8d5-7e92-4a8f-9c18-69457c7df099" />
<img width="1889" height="501" alt="螢幕擷取畫面 2026-04-30 011310" src="https://github.com/user-attachments/assets/7ad07f71-780e-4a44-9010-bb524ec2f55b" />


