/**
 * admin-auth.js - Quản lý phiên đăng nhập & Phân quyền Cán bộ / Admin
 */

function getLoggedInUser() {
    try {
        const raw = localStorage.getItem('admin_user');
        if (raw) {
            const parsed = JSON.parse(raw);
            if (parsed && parsed.tenDangNhap) return parsed;
        }
    } catch (e) { }

    // Mặc định đăng nhập với Quản trị viên nếu chưa đăng nhập
    return {
        id: 1,
        tenDangNhap: 'admin_khaothi',
        hoTen: 'TS. Trần Quang Hưng',
        vaiTro: 'Admin',
        email: 'hung.tq@moet.edu.vn'
    };
}

function setLoggedInUser(user) {
    localStorage.setItem('admin_user', JSON.stringify(user));
}

function logoutAdmin() {
    if (confirm('Bạn có chắc chắn muốn đăng xuất khỏi Cổng Quản trị?')) {
        localStorage.removeItem('admin_user');
        window.location.href = '/Account/Login';
    }
}

function initAdminAuth() {
    const user = getLoggedInUser();
    const isAdmin = (user.vaiTro === 'Admin');

    // 1. Cập nhật Profile Info Widget trên Sidebar
    const profileContainers = document.querySelectorAll('.rounded-2xl.bg-slate-900\\/90');
    profileContainers.forEach(container => {
        const initial = isAdmin ? 'AD' : 'CB';
        const roleLabel = isAdmin ? 'Quản trị viên (Admin)' : 'Cán bộ Khảo thí';
        const avatarBg = isAdmin ? 'from-blue-600 to-indigo-600' : 'from-emerald-600 to-teal-600';

        container.innerHTML = `
            <div class="relative w-9 h-9 rounded-xl bg-gradient-to-tr ${avatarBg} flex items-center justify-center text-white font-extrabold text-xs shadow-inner flex-shrink-0">
                ${initial}
                <span class="absolute -bottom-0.5 -right-0.5 w-2.5 h-2.5 rounded-full ${isAdmin ? 'bg-emerald-500' : 'bg-blue-400'} border-2 border-slate-900"></span>
            </div>
            <div class="truncate flex-1">
                <div class="text-xs font-bold text-white truncate flex items-center gap-1.5">
                    <span>${user.hoTen}</span>
                </div>
                <div class="text-[10px] ${isAdmin ? 'text-blue-400' : 'text-emerald-400'} font-medium truncate flex items-center gap-1">
                    <span class="w-1.5 h-1.5 rounded-full ${isAdmin ? 'bg-blue-400' : 'bg-emerald-400'}"></span>
                    <span>${roleLabel}</span>
                </div>
            </div>
        `;
    });

    // 2. Thêm nút Đăng xuất dưới chân Sidebar (gọn gàng, chuẩn giao diện)
    const aside = document.querySelector('aside');
    if (aside) {
        const bottomDiv = aside.querySelector('.p-3.border-t');
        if (bottomDiv && !document.getElementById('btn-logout-sidebar')) {
            const logoutBtn = document.createElement('button');
            logoutBtn.id = 'btn-logout-sidebar';
            logoutBtn.type = 'button';
            logoutBtn.className = 'w-full mt-2 flex items-center justify-center gap-2 px-3 py-2 rounded-lg text-xs font-semibold text-rose-300 bg-rose-950/40 border border-rose-900/40 hover:bg-rose-900/50 transition';
            logoutBtn.innerHTML = `
                <svg class="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M17 16l4-4m0 0l-4-4m4 4H7m6 4v1a3 3 0 01-3 3H6a3 3 0 01-3-3V7a3 3 0 013-3h4a3 3 0 013 3v1"/></svg>
                <span>Đăng xuất (${user.tenDangNhap})</span>
            `;
            logoutBtn.onclick = logoutAdmin;
            bottomDiv.appendChild(logoutBtn);
        }
    }

    // 3. Phân quyền truy cập chức năng (Role-based Access Control)
    if (!isAdmin) {
        // Cán bộ khảo thí: Bị khóa chức năng "Phân quyền người dùng"
        const phanQuyenLinks = document.querySelectorAll('a[href="/Admin/PhanQuyen"]');
        phanQuyenLinks.forEach(link => {
            link.classList.remove('bg-gradient-to-r', 'from-[#1E3A8A]', 'to-[#2563EB]', 'text-white');
            link.classList.add('text-slate-500', 'hover:bg-slate-900', 'cursor-not-allowed', 'opacity-60');
            link.innerHTML = `
                <div class="flex items-center justify-between w-full">
                    <div class="flex items-center gap-3">
                        <svg class="w-4 h-4 text-slate-500" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 15v2m-6 4h12a2 2 0 002-2v-6a2 2 0 00-2-2H6a2 2 0 00-2 2v6a2 2 0 002 2zm10-10V7a4 4 0 00-8 0v4h8z"/></svg>
                        <span>Phân quyền người dùng</span>
                    </div>
                    <span class="text-[9px] px-1.5 py-0.5 rounded bg-amber-500/20 text-amber-300 font-bold border border-amber-500/30">Chỉ Admin</span>
                </div>
            `;
            link.addEventListener('click', (e) => {
                e.preventDefault();
                alert('TÀI KHOẢN KHÔNG CÓ QUYỀN:\nBạn đang đăng nhập với vai trò "Cán Bộ Khảo Thí". Chức năng "Phân quyền người dùng" chỉ dành riêng cho Quản Trị Viên (Admin).');
            });
        });

        // Cán bộ khảo thí: Bị khóa chức năng "Nhật ký hệ thống (Audit Log)"
        const auditLinks = document.querySelectorAll('a[href="/Admin/AuditLog"]');
        auditLinks.forEach(link => {
            link.classList.remove('bg-gradient-to-r', 'from-[#1E3A8A]', 'to-[#2563EB]', 'text-white');
            link.classList.add('text-slate-500', 'hover:bg-slate-900', 'cursor-not-allowed', 'opacity-60');
            link.innerHTML = `
                <div class="flex items-center justify-between w-full">
                    <div class="flex items-center gap-3">
                        <svg class="w-4 h-4 text-slate-500" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 15v2m-6 4h12a2 2 0 002-2v-6a2 2 0 00-2-2H6a2 2 0 00-2 2v6a2 2 0 002 2zm10-10V7a4 4 0 00-8 0v4h8z"/></svg>
                        <span>Nhật ký hệ thống (Audit)</span>
                    </div>
                    <span class="text-[9px] px-1.5 py-0.5 rounded bg-rose-500/20 text-rose-300 font-bold border border-rose-500/30">Chỉ Admin</span>
                </div>
            `;
            link.addEventListener('click', (e) => {
                e.preventDefault();
                alert('TÀI KHOẢN KHÔNG CÓ QUYỀN:\nBạn đang đăng nhập với vai trò "Cán Bộ Khảo Thí". Cán bộ khảo thí không được xem Nhật ký hệ thống (Audit Log). Chức năng này chỉ dành riêng cho Quản Trị Viên (Admin) phục vụ công tác thanh tra, giám sát an toàn thông tin.');
            });
        });

        // Nếu Cán bộ khảo thí đang cố tình vào trang /Admin/PhanQuyen bằng URL
        if (window.location.pathname.toLowerCase().includes('/admin/phanquyen')) {
            const contentArea = document.querySelector('.flex-1.p-6') || document.querySelector('main');
            if (contentArea) {
                contentArea.innerHTML = `
                    <div class="max-w-xl mx-auto mt-16 bg-white p-8 rounded-2xl border border-amber-200 shadow-sm text-center space-y-4">
                        <div class="w-16 h-16 bg-amber-100 text-amber-600 rounded-full flex items-center justify-center mx-auto shadow-inner">
                            <svg class="w-8 h-8" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 15v2m-6 4h12a2 2 0 002-2v-6a2 2 0 00-2-2H6a2 2 0 00-2 2v6a2 2 0 002 2zm10-10V7a4 4 0 00-8 0v4h8z"/></svg>
                        </div>
                        <h3 class="text-lg font-bold text-slate-900">Giới Hạn Quyền Truy Cập (Access Denied)</h3>
                        <p class="text-xs text-slate-600 leading-relaxed">
                            Tài khoản hiện tại của bạn là: <strong class="text-slate-900 font-bold">${user.hoTen}</strong> (<span class="font-mono text-blue-800">${user.tenDangNhap}</span>)<br>
                            Vai trò: <span class="px-2 py-0.5 rounded bg-emerald-100 text-emerald-800 font-bold text-[11px]">${user.vaiTro}</span>.<br><br>
                            Theo chính sách phân quyền hệ thống, <strong>Cán bộ Khảo thí</strong> chỉ thực hiện các nghiệp vụ văn bằng (Tổng quan, Quản lý chứng chỉ, Thí sinh, Cấp bản cứng, Excel) và <strong>không có quyền</strong> xem hoặc thay đổi tài khoản, mật khẩu của người khác.
                        </p>
                        <div class="pt-4 border-t flex flex-col sm:flex-row items-center justify-center gap-3">
                            <a href="/Admin" class="w-full sm:w-auto px-4 py-2 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded-lg text-xs font-bold text-center">
                                &larr; Về Tổng Quan Dashboard
                            </a>
                            <a href="/Account/Login" class="w-full sm:w-auto px-4 py-2 bg-[#1E3A8A] hover:bg-blue-900 text-white rounded-lg text-xs font-bold shadow text-center">
                                Đăng Nhập Tài Khoản Admin
                            </a>
                        </div>
                    </div>
                `;
            }
        }

        // Nếu Cán bộ khảo thí đang cố tình vào trang /Admin/AuditLog bằng URL
        if (window.location.pathname.toLowerCase().includes('/admin/auditlog')) {
            const mainAudit = document.querySelector('main');
            if (mainAudit) {
                mainAudit.innerHTML = `
                    <div class="max-w-xl mx-auto mt-16 bg-white p-8 rounded-2xl border border-rose-200 shadow-sm text-center space-y-4">
                        <div class="w-16 h-16 bg-rose-100 text-rose-600 rounded-full flex items-center justify-center mx-auto shadow-inner">
                            <svg class="w-8 h-8" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z"/></svg>
                        </div>
                        <h3 class="text-lg font-bold text-slate-900">Từ Chối Quyền Truy Cập (Access Denied)</h3>
                        <p class="text-xs text-slate-600 leading-relaxed">
                            Tài khoản hiện tại của bạn là: <strong class="text-slate-900 font-bold">${user.hoTen}</strong> (<span class="font-mono text-blue-800">${user.tenDangNhap}</span>)<br>
                            Vai trò: <span class="px-2 py-0.5 rounded bg-emerald-100 text-emerald-800 font-bold text-[11px]">${user.vaiTro}</span>.<br><br>
                            <strong>Cán bộ Khảo thí không được xem Nhật ký hệ thống (Audit Log).</strong><br>
                            Toàn bộ lịch sử thao tác, địa chỉ IP và mã băm kiểm toán chỉ được cung cấp độc quyền cho <strong>Quản trị viên cấp cao (Admin)</strong> nhằm phục vụ công tác thanh tra, giám sát an toàn dữ liệu văn bằng.
                        </p>
                        <div class="pt-4 border-t flex flex-col sm:flex-row items-center justify-center gap-3">
                            <a href="/Admin" class="w-full sm:w-auto px-4 py-2 bg-slate-100 hover:bg-slate-200 text-slate-700 rounded-lg text-xs font-bold text-center">
                                &larr; Về Tổng Quan Dashboard
                            </a>
                            <a href="/Account/Login" class="w-full sm:w-auto px-4 py-2 bg-[#1E3A8A] hover:bg-blue-900 text-white rounded-lg text-xs font-bold shadow text-center">
                                Đăng Nhập Tài Khoản Admin
                            </a>
                        </div>
                    </div>
                `;
            }
        }
    }
}

document.addEventListener('DOMContentLoaded', initAdminAuth);
