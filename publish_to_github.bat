@echo off
chcp 65001 >nul
echo ========================================
echo 发布项目到GitHub
echo ========================================
echo.

cd /d "%~dp0"

echo [1/7] 检查Git安装...
git --version
if errorlevel 1 (
    echo 错误：未找到Git！请确保Git已安装并添加到PATH环境变量中。
    echo 如果刚安装Git，请重启终端后再运行此脚本。
    pause
    exit /b 1
)
echo Git已安装
echo.

echo [2/7] 初始化Git仓库...
if exist .git (
    echo Git仓库已存在，跳过初始化
) else (
    git init
    if errorlevel 1 (
        echo 错误：初始化Git仓库失败
        pause
        exit /b 1
    )
    echo Git仓库初始化成功
)
echo.

echo [3/7] 添加文件到暂存区...
git add .
if errorlevel 1 (
    echo 错误：添加文件失败
    pause
    exit /b 1
)
echo 文件已添加到暂存区
echo.

echo [4/7] 创建提交...
git commit -m "first commit"
if errorlevel 1 (
    echo 警告：提交失败（可能是没有新文件需要提交）
    echo 继续执行...
)
echo.

echo [5/7] 设置主分支为main...
git branch -M main
if errorlevel 1 (
    echo 警告：设置分支失败（可能已经是main分支）
)
echo.

echo [6/7] 添加远程仓库...
git remote remove origin 2>nul
git remote add origin https://github.com/527DreamCompany/Sprint-Escape-Council-Pursuit.git
if errorlevel 1 (
    echo 错误：添加远程仓库失败
    pause
    exit /b 1
)
echo 远程仓库已添加
echo.

echo [7/7] 推送到GitHub...
echo 注意：首次推送可能需要输入GitHub用户名和密码（或Personal Access Token）
git push -u origin main
if errorlevel 1 (
    echo.
    echo 错误：推送失败！
    echo 可能的原因：
    echo 1. 需要输入GitHub凭据
    echo 2. 网络连接问题
    echo 3. 仓库权限问题
    echo.
    echo 请检查错误信息并重试
    pause
    exit /b 1
)

echo.
echo ========================================
echo 发布成功！
echo ========================================
echo 项目已推送到：https://github.com/527DreamCompany/Sprint-Escape-Council-Pursuit
echo.
pause
