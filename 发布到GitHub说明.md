# 发布项目到GitHub说明

## 方法1：使用批处理脚本（推荐）

1. 双击运行 `publish_to_github.bat` 文件
2. 按照提示操作
3. 首次推送时可能需要输入GitHub用户名和密码

## 方法2：手动执行命令

如果批处理脚本无法运行，请手动在命令行中执行以下命令：

### 步骤1：打开命令行
- 按 `Win + R`，输入 `cmd`，按回车
- 或者在项目文件夹中，按住 `Shift` 键，右键点击空白处，选择"在此处打开PowerShell窗口"

### 步骤2：进入项目目录
```cmd
cd /d "d:\unity study\unity big homework"
```

### 步骤3：执行Git命令

**如果是新仓库：**
```cmd
git init
git add .
git commit -m "first commit"
git branch -M main
git remote add origin https://github.com/527DreamCompany/Sprint-Escape-Council-Pursuit.git
git push -u origin main
```

**如果仓库已存在：**
```cmd
git remote add origin https://github.com/527DreamCompany/Sprint-Escape-Council-Pursuit.git
git branch -M main
git push -u origin main
```

## 常见问题

### 1. 提示"git不是内部或外部命令"
- **解决方法**：重启终端/命令行窗口
- 如果还是不行，需要将Git添加到系统PATH环境变量

### 2. 推送时需要输入用户名和密码
- 输入你的GitHub用户名
- 密码需要使用Personal Access Token（不是GitHub密码）
- 创建Token：GitHub → Settings → Developer settings → Personal access tokens → Tokens (classic) → Generate new token

### 3. 提示"remote origin already exists"
- 执行：`git remote remove origin`
- 然后重新执行：`git remote add origin https://github.com/527DreamCompany/Sprint-Escape-Council-Pursuit.git`

### 4. 推送失败
- 检查网络连接
- 确认GitHub仓库已创建
- 确认有推送权限

## 注意事项

- `.gitignore` 文件已创建，会自动排除Unity的临时文件（Library、Temp等）
- `README.md` 文件已创建，包含项目说明
- 首次推送可能需要一些时间，取决于文件大小
