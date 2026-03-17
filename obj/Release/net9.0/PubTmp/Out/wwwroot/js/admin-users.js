let archiveUserId = null;
let currentPage = 1;
let currentPageSize = 10;
let currentFilters = {
    search: '',
    role: '',
    status: '',
    subscription: ''
};
let searchTimeout = null;

// Load users data via AJAX
function loadUsers(page = 1, pageSize = currentPageSize, resetFilters = false) {
    if (resetFilters) {
        currentFilters = { search: '', role: '', status: '', subscription: '' };
    }

    currentPage = page;
    currentPageSize = pageSize;

    // Show loading state
    const tbody = document.querySelector('.data-table tbody');
    tbody.innerHTML = '<tr><td colspan="10" style="text-align: center; padding: 2rem;"><i class="bi bi-arrow-repeat" style="font-size: 24px; animation: spin 1s linear infinite;"></i><br>Loading...</td></tr>';

    // Build query string
    const params = new URLSearchParams({
        page: page,
        pageSize: pageSize,
        search: currentFilters.search,
        role: currentFilters.role,
        status: currentFilters.status,
        subscription: currentFilters.subscription
    });

    // Fetch data
    fetch(`/Admin/GetUsersData?${params}`)
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                renderUsersTable(data.users);
                renderPagination(data.currentPage, data.totalPages, data.pageSize, data.totalRecords);
            } else {
                tbody.innerHTML = '<tr><td colspan="10" style="text-align: center; padding: 2rem; color: red;">Error loading users</td></tr>';
            }
        })
        .catch(error => {
            console.error('Error:', error);
            tbody.innerHTML = '<tr><td colspan="10" style="text-align: center; padding: 2rem; color: red;">Error loading users</td></tr>';
        });
}

// Render users table
function renderUsersTable(users) {
    const tbody = document.querySelector('.data-table tbody');
    
    if (!users || users.length === 0) {
        tbody.innerHTML = '<tr><td colspan="10" style="text-align: center; padding: 2rem;">No users found.</td></tr>';
        return;
    }

    let html = '';
    users.forEach((user, index) => {
        const counter = ((currentPage - 1) * currentPageSize) + index + 1;
        const userName = user.fullName || 'Unknown';
        const authorInitials = userName.split(' ')
            .map(n => n.length > 0 ? n[0].toUpperCase() : '')
            .join('')
            .substring(0, 2);
        
        const roleBadge = {
            'Admin': 'badge-danger',
            'Content Manager': 'badge-warning',
            'Student': 'badge-primary'
        }[user.roleName] || 'badge-secondary';
        
        const statusClass = {
            'Active': 'status-published',
            'Inactive': 'status-archived'
        }[user.status] || 'status-draft';
        
        html += `
            <tr>
                <td><input type="checkbox" class="row-checkbox" data-user-id="${user.userId}"></td>
                <td><strong>#${String(counter).padStart(3, '0')}</strong></td>
                <td>
                    <div class="item-title">
                        <div class="author-avatar" style="margin-right: 10px;">${authorInitials}</div>
                        <div>
                            <span class="title-text">${userName}</span>
                        </div>
                    </div>
                </td>
                <td>${user.email}</td>
                <td><span class="badge ${roleBadge}">${user.roleName}</span></td>
                <td><span class="status-badge ${statusClass}">${user.status}</span></td>
                <td><span class="metric-value">${user.knowledgeItemCount}</span></td>
                <td>
                    ${user.hasSubscription 
                        ? '<span class="badge badge-success"><i class="bi bi-check-circle-fill"></i> Active</span>'
                        : '<span class="badge badge-secondary"><i class="bi bi-x-circle"></i> None</span>'}
                </td>
                <td>${user.createdAt}</td>
                <td>
                    <div class="action-buttons">
                        <button class="btn-action btn-view" title="View" onclick="openViewModal(${user.userId})">
                            <span><i class="bi bi-eye"></i></span>
                        </button>
                        <button class="btn-action btn-edit" title="Edit" onclick="openEditModal(${user.userId})">
                            <span><i class="bi bi-pencil-square"></i></span>
                        </button>
                        <button class="btn-action btn-delete" title="Archive" onclick="openArchiveModal(${user.userId}, '${userName}')">
                            <span><i class="bi bi-archive"></i></span>
                        </button>
                    </div>
                </td>
            </tr>
        `;
    });
    
    tbody.innerHTML = html;
}

// Render pagination
function renderPagination(currentPage, totalPages, pageSize, totalRecords) {
    const paginationDiv = document.querySelector('.pagination');
    
    let html = '';
    
    // Previous button
    if (currentPage > 1) {
        html += `<a href="#" class="page-btn" onclick="event.preventDefault(); loadUsers(${currentPage - 1})"><i class="bi bi-chevron-left"></i> Previous</a>`;
    } else {
        html += `<button class="page-btn" disabled><i class="bi bi-chevron-left"></i> Previous</button>`;
    }
    
    // Calculate page range
    let startPage = Math.max(1, currentPage - 2);
    let endPage = Math.min(totalPages, currentPage + 2);
    
    if (currentPage <= 3) {
        endPage = Math.min(5, totalPages);
    }
    if (currentPage > totalPages - 3) {
        startPage = Math.max(1, totalPages - 4);
    }
    
    // Show first page
    if (startPage > 1) {
        html += `<a href="#" class="page-btn" onclick="event.preventDefault(); loadUsers(1)">1</a>`;
        if (startPage > 2) {
            html += `<span class="page-ellipsis">...</span>`;
        }
    }
    
    // Page numbers
    for (let i = startPage; i <= endPage; i++) {
        if (i === currentPage) {
            html += `<button class="page-btn active">${i}</button>`;
        } else {
            html += `<a href="#" class="page-btn" onclick="event.preventDefault(); loadUsers(${i})">${i}</a>`;
        }
    }
    
    // Show last page
    if (endPage < totalPages) {
        if (endPage < totalPages - 1) {
            html += `<span class="page-ellipsis">...</span>`;
        }
        html += `<a href="#" class="page-btn" onclick="event.preventDefault(); loadUsers(${totalPages})">${totalPages}</a>`;
    }
    
    // Next button
    if (currentPage < totalPages) {
        html += `<a href="#" class="page-btn" onclick="event.preventDefault(); loadUsers(${currentPage + 1})">Next <i class="bi bi-chevron-right"></i></a>`;
    } else {
        html += `<button class="page-btn" disabled>Next <i class="bi bi-chevron-right"></i></button>`;
    }
    
    paginationDiv.innerHTML = html;
    
    // Update pagination info
    const paginationInfo = document.querySelector('.pagination').nextElementSibling;
    if (paginationInfo) {
        const start = (currentPage - 1) * pageSize + 1;
        const end = Math.min(currentPage * pageSize, totalRecords);
        paginationInfo.innerHTML = `Showing ${start} to ${end} of ${totalRecords} users`;
    }
}

// Live search with debouncing
function handleSearchInput() {
    clearTimeout(searchTimeout);
    searchTimeout = setTimeout(function() {
        applyFilters();
    }, 500); // Reduced to 500ms for faster response
}

// Apply filters
function applyFilters() {
    currentFilters.search = document.getElementById('searchInput').value.trim();
    currentFilters.role = document.getElementById('roleFilter').value;
    currentFilters.status = document.getElementById('statusFilter').value;
    currentFilters.subscription = document.getElementById('subscriptionFilter').value;
    
    loadUsers(1); // Reset to page 1 when filtering
}

// Reset all filters
function resetFilters() {
    document.getElementById('searchInput').value = '';
    document.getElementById('roleFilter').value = '';
    document.getElementById('statusFilter').value = '';
    document.getElementById('subscriptionFilter').value = '';
    
    loadUsers(1, currentPageSize, true);
}

// Handle Enter key in search input
function handleSearchEnter(event) {
    if (event.key === 'Enter') {
        event.preventDefault();
        clearTimeout(searchTimeout);
        applyFilters();
    }
}

// Change page size
function changePageSize(pageSize) {
    loadUsers(1, parseInt(pageSize));
}

// Initialize on page load
document.addEventListener('DOMContentLoaded', function() {
    // Get initial page size from selector
    const pageSizeSelector = document.getElementById('pageSizeSelector');
    if (pageSizeSelector) {
        currentPageSize = parseInt(pageSizeSelector.value);
    }
    
    // Get current page from pagination if exists
    const activePageBtn = document.querySelector('.page-btn.active');
    if (activePageBtn) {
        currentPage = parseInt(activePageBtn.textContent);
    }
    
    // Load initial data via AJAX
    loadUsers(1);
    
    // Select all functionality
    document.getElementById('selectAll')?.addEventListener('change', function() {
        document.querySelectorAll('.row-checkbox').forEach(checkbox => {
            checkbox.checked = this.checked;
        });
    });
});

function openArchiveModal(id, name) {
    archiveUserId = id;
    document.getElementById('archiveUserName').textContent = name;
    document.getElementById('archiveModal').style.display = 'flex';
}

function closeArchiveModal() {
    document.getElementById('archiveModal').style.display = 'none';
    archiveUserId = null;
}

function confirmArchive() {
    if (archiveUserId) {
        const form = document.createElement('form');
        form.method = 'POST';
        form.action = '/Admin/ArchiveUser';
        
        const input = document.createElement('input');
        input.type = 'hidden';
        input.name = 'id';
        input.value = archiveUserId;
        
        const token = document.querySelector('input[name="__RequestVerificationToken"]');
        if (token) {
            form.appendChild(token.cloneNode());
        }
        
        form.appendChild(input);
        document.body.appendChild(form);
        form.submit();
    }
}

function bulkActivate() {
    const selected = document.querySelectorAll('.row-checkbox:checked');
    if (selected.length === 0) {
        alert('Please select users to activate');
        return;
    }
    alert('Bulk activate: ' + selected.length + ' users');
}

function bulkDeactivate() {
    const selected = document.querySelectorAll('.row-checkbox:checked');
    if (selected.length === 0) {
        alert('Please select users to deactivate');
        return;
    }
    alert('Bulk deactivate: ' + selected.length + ' users');
}

function bulkArchive() {
    const selected = document.querySelectorAll('.row-checkbox:checked');
    if (selected.length === 0) {
        alert('Please select users to archive');
        return;
    }
    if (confirm('Are you sure you want to archive ' + selected.length + ' users? They will be moved to Archived Users.')) {
        alert('Bulk archive: ' + selected.length + ' users');
    }
}

function exportUsers() {
    alert('Export functionality coming soon! This will export user data to CSV/Excel.');
}
