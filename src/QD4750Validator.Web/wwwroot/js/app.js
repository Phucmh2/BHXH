/* QĐ4750 Validator — App JS */
(function () {
    'use strict';

    // ─── Sidebar toggle ────────────────────────────────────────────────────────
    var sidebar  = document.getElementById('sidebar');
    var content  = document.querySelector('.app-content');
    var toggleBtn = document.getElementById('sidebarToggle');
    var collapsed = false;

    if (toggleBtn && sidebar) {
        toggleBtn.addEventListener('click', function () {
            collapsed = !collapsed;
            if (window.innerWidth <= 768) {
                sidebar.classList.toggle('mobile-open');
            } else {
                if (collapsed) {
                    sidebar.classList.add('collapsed');
                    if (content) content.classList.add('expanded');
                } else {
                    sidebar.classList.remove('collapsed');
                    if (content) content.classList.remove('expanded');
                }
            }
        });
    }

    // Close sidebar on mobile when clicking outside
    document.addEventListener('click', function (e) {
        if (window.innerWidth <= 768 && sidebar &&
            !sidebar.contains(e.target) && !toggleBtn.contains(e.target)) {
            sidebar.classList.remove('mobile-open');
        }
    });

    // ─── Auto-dismiss alerts ───────────────────────────────────────────────────
    setTimeout(function () {
        document.querySelectorAll('.alert.alert-success, .alert.alert-danger').forEach(function (el) {
            var bsAlert = bootstrap.Alert.getOrCreateInstance(el);
            if (bsAlert) bsAlert.close();
        });
    }, 5000);

    // ─── DataTables init (if present) ─────────────────────────────────────────
    if (typeof $.fn !== 'undefined' && typeof $.fn.DataTable !== 'undefined') {
        $('.dt-table').DataTable({
            language: {
                url: '',
                search: 'Tìm kiếm:',
                lengthMenu: 'Hiển thị _MENU_ dòng',
                info: 'Hiển thị _START_–_END_ / _TOTAL_ dòng',
                paginate: { first: '«', last: '»', next: '›', previous: '‹' },
                zeroRecords: 'Không có dữ liệu',
                emptyTable: 'Không có dữ liệu'
            },
            pageLength: 25,
            order: []
        });
    }

    // ─── Sidebar menu groups ──────────────────────────────────────────────────
    // Mặc định: TẤT CẢ nhóm MỞ. User có thể bấm mũi tên/header để thu gọn,
    // preference lưu vào localStorage ('sg_<gid>' = '1' thu gọn, '0' mở).
    function findGroupBody(hdr) {
        // Ưu tiên tìm body qua quan hệ next-sibling (tin cậy hơn getElementById)
        var sib = hdr.nextElementSibling;
        while (sib) {
            if (sib.classList && sib.classList.contains('menu-group-body'))    return sib;
            if (sib.classList && sib.classList.contains('menu-section-header')) return null;
            sib = sib.nextElementSibling;
        }
        var gid = hdr.dataset.group;
        return gid ? document.getElementById(gid) : null;
    }

    // Áp dụng trạng thái ban đầu: mở hết, chỉ thu gọn nếu user đã từng chọn thu gọn
    document.querySelectorAll('.menu-section-header').forEach(function (hdr) {
        var body = findGroupBody(hdr);
        if (!body) return;
        var gid    = hdr.dataset.group;
        var stored = gid ? localStorage.getItem('sg_' + gid) : null;
        // Chỉ thu gọn nếu đã lưu preference = '1'. Mọi trường hợp khác → MỞ.
        var collapse = (stored === '1');
        hdr.classList.toggle('collapsed',  collapse);
        body.classList.toggle('collapsed', collapse);
    });

    // Click handler — gắn trực tiếp trên từng header
    document.querySelectorAll('.menu-section-header').forEach(function (hdr) {
        hdr.addEventListener('click', function (e) {
            if (e.target.closest('a')) return;  // bỏ qua nếu click vào link con
            var body = findGroupBody(hdr);
            if (!body) return;
            var willCollapse = !body.classList.contains('collapsed');
            hdr.classList.toggle('collapsed',  willCollapse);
            body.classList.toggle('collapsed', willCollapse);
            var gid = hdr.dataset.group;
            if (gid) {
                try { localStorage.setItem('sg_' + gid, willCollapse ? '1' : '0'); }
                catch (err) { /* ignore */ }
            }
        });
    });

    // ─── Confirm dangerous actions ─────────────────────────────────────────────
    document.querySelectorAll('[data-confirm]').forEach(function (el) {
        el.addEventListener('click', function (e) {
            if (!confirm(el.dataset.confirm)) e.preventDefault();
        });
    });

    // ─── Copy to clipboard ─────────────────────────────────────────────────────
    document.querySelectorAll('[data-copy]').forEach(function (el) {
        el.addEventListener('click', function () {
            navigator.clipboard.writeText(el.dataset.copy).then(function () {
                var orig = el.innerHTML;
                el.innerHTML = '<i class="fas fa-check"></i>';
                setTimeout(function () { el.innerHTML = orig; }, 1500);
            });
        });
    });

})();
