let deleteItemId = null;
let currentPage = 1;
let currentPageSize = 10;
let currentFilters = {
    search: '',
    category: '',
    status: '',
    author: ''
};
let searchTimeout = null;

// Load knowledge items data via AJAX
function loadKnowledgeItems(page = 1, pageSize = currentPageSize, resetFilters = false) {
    if (resetFilters) {
        currentFilters = { search: '', category: '', status: '', author: '' };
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
        category: currentFilters.category,
        status: currentFilters.status,
        author: currentFilters.author
    });

    // Fetch data
    fetch(`/Admin/GetKnowledgeData?${params}`)
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                renderKnowledgeTable(data.items);
                renderPagination(data.currentPage, data.totalPages, data.pageSize, data.totalRecords);
            } else {
                tbody.innerHTML = '<tr><td colspan="10" style="text-align: center; padding: 2rem; color: red;">Error loading knowledge items</td></tr>';
            }
        })
        .catch(error => {
            console.error('Error:', error);
            tbody.innerHTML = '<tr><td colspan="10" style="text-align: center; padding: 2rem; color: red;">Error loading knowledge items</td></tr>';
        });
}

// Render knowledge items table
function renderKnowledgeTable(items) {
    const tbody = document.querySelector('.data-table tbody');
    
    if (!items || items.length === 0) {
        tbody.innerHTML = '<tr><td colspan="10" style="text-align: center; padding: 2rem;">No knowledge items found.</td></tr>';
        return;
    }

    let html = '';
    items.forEach((item, index) => {
        const counter = ((currentPage - 1) * currentPageSize) + index + 1;
        const authorName = item.authorName || 'Unknown';
        const authorInitials = authorName.split(' ')
            .map(n => n.length > 0 ? n[0].toUpperCase() : '')
            .join('')
            .substring(0, 2);
        
        const categoryBadge = {
            'Programming': 'badge-primary',
            'Design': 'badge-info',
            'Data Science': 'badge-success',
            'Business': 'badge-secondary',
            'Marketing': 'badge-warning'
        }[item.categoryName] || 'badge-primary';
        
        const statusClass = {
            'Published': 'status-published',
            'Draft': 'status-draft',
            'Archived': 'status-archived'
        }[item.status] || 'status-draft';
        
        const icon = {
            'Programming': 'bi-laptop',
            'Design': 'bi-palette',
            'Data Science': 'bi-file-earmark-text',
            'Business': 'bi-briefcase',
            'Marketing': 'bi-bullseye'
        }[item.categoryName] || 'bi-file-earmark-text';
        
        html += `
            <tr>
                <td><input type="checkbox" class="row-checkbox" data-item-id="${item.knowledgeId}"></td>
                <td><strong>#${String(counter).padStart(3, '0')}</strong></td>
                <td>
                    <div class="item-title">
                        <span class="item-icon"><i class="bi ${icon}"></i></span>
                        <div>
                            <span class="title-text">${item.title}</span>
                            <span class="title-subtitle">${item.description}</span>
                        </div>
                    </div>
                </td>
                <td><span class="badge ${categoryBadge}">${item.categoryName}</span></td>
                <td>
                    <div class="author-cell">
                        <div class="author-avatar">${authorInitials}</div>
                        <span>${authorName}</span>
                    </div>
                </td>
                <td><span class="status-badge ${statusClass}">${item.status}</span></td>
                <td><span class="metric-value">${item.downloadCount}</span></td>
                <td><span class="metric-value">${item.views}</span></td>
                <td>${item.createdAt}</td>
                <td>
                    <div class="action-buttons">
                        <button class="btn-action btn-view" title="View" onclick="openViewModal(${item.knowledgeId})">
                            <span><i class="bi bi-eye"></i></span>
                        </button>
                        <button class="btn-action btn-edit" title="Edit" onclick="openEditModal(${item.knowledgeId})">
                            <span><i class="bi bi-pencil-square"></i></span>
                        </button>
                        <button class="btn-action btn-delete" title="Archive" onclick="openArchiveModal(${item.knowledgeId}, '${item.title.replace(/'/g, "\\'")}')">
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
        html += `<button class="page-btn" onclick="loadKnowledgeItems(${currentPage - 1})" title="Previous page"><i class="bi bi-chevron-left"></i></button>`;
    } else {
        html += `<button class="page-btn" disabled title="Previous page"><i class="bi bi-chevron-left"></i></button>`;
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
        html += `<button class="page-btn" onclick="loadKnowledgeItems(1)">1</button>`;
        if (startPage > 2) {
            html += `<span class="page-ellipsis">...</span>`;
        }
    }
    
    // Page numbers
    for (let i = startPage; i <= endPage; i++) {
        if (i === currentPage) {
            html += `<button class="page-btn active">${i}</button>`;
        } else {
            html += `<button class="page-btn" onclick="loadKnowledgeItems(${i})">${i}</button>`;
        }
    }
    
    // Show last page
    if (endPage < totalPages) {
        if (endPage < totalPages - 1) {
            html += `<span class="page-ellipsis">...</span>`;
        }
        html += `<button class="page-btn" onclick="loadKnowledgeItems(${totalPages})">${totalPages}</button>`;
    }
    
    // Next button
    if (currentPage < totalPages) {
        html += `<button class="page-btn" onclick="loadKnowledgeItems(${currentPage + 1})" title="Next page"><i class="bi bi-chevron-right"></i></button>`;
    } else {
        html += `<button class="page-btn" disabled title="Next page"><i class="bi bi-chevron-right"></i></button>`;
    }
    
    paginationDiv.innerHTML = html;
    
    // Update pagination info
    const start = (currentPage - 1) * pageSize + 1;
    const end = Math.min(currentPage * pageSize, totalRecords);
    document.getElementById('startItem').textContent = start;
    document.getElementById('endItem').textContent = end;
    document.getElementById('totalItems').textContent = totalRecords;
}

// Live search with debouncing
function handleSearchInput() {
    clearTimeout(searchTimeout);
    searchTimeout = setTimeout(function() {
        applyFilters();
    }, 500);
}

// Apply filters
function applyFilters() {
    currentFilters.search = document.getElementById('searchInput').value.trim();
    currentFilters.category = document.getElementById('categoryFilter').value;
    currentFilters.status = document.getElementById('statusFilter').value;
    currentFilters.author = document.getElementById('authorFilter').value;
    
    loadKnowledgeItems(1);
}

// Reset all filters
function resetFilters() {
    document.getElementById('searchInput').value = '';
    document.getElementById('categoryFilter').value = '';
    document.getElementById('statusFilter').value = '';
    document.getElementById('authorFilter').value = '';
    
    loadKnowledgeItems(1, currentPageSize, true);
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
    loadKnowledgeItems(1, parseInt(pageSize));
}

// Archive Modal Functions
function openArchiveModal(id, name) {
    deleteItemId = id;
    document.getElementById('archiveItemName').textContent = name;
    document.getElementById('archiveModal').style.display = 'flex';
}

function closeArchiveModal() {
    document.getElementById('archiveModal').style.display = 'none';
    deleteItemId = null;
}

function confirmArchive() {
    if (deleteItemId) {
        // Create a form and submit it
        const form = document.createElement('form');
        form.method = 'POST';
        form.action = '/Admin/ArchiveKnowledgeItem';
        
        const input = document.createElement('input');
        input.type = 'hidden';
        input.name = 'id';
        input.value = deleteItemId;
        
        const token = document.querySelector('input[name="__RequestVerificationToken"]');
        if (token) {
            form.appendChild(token.cloneNode());
        }
        
        form.appendChild(input);
        document.body.appendChild(form);
        form.submit();
    }
}

// Export Data
function exportData() {
    alert('Exporting data to CSV...');
}

// Bulk Actions
function bulkPublish() {
    const selected = document.querySelectorAll('.row-checkbox:checked');
    if (selected.length === 0) {
        alert('Please select items to publish');
        return;
    }
    alert(`Publishing ${selected.length} item(s)...`);
}

function bulkArchive() {
    const selected = document.querySelectorAll('.row-checkbox:checked');
    if (selected.length === 0) {
        alert('Please select items to archive');
        return;
    }
    alert(`Archiving ${selected.length} item(s)...`);
}

function bulkDelete() {
    const selected = document.querySelectorAll('.row-checkbox:checked');
    if (selected.length === 0) {
        alert('Please select items to delete');
        return;
    }
    if (confirm(`Are you sure you want to delete ${selected.length} item(s)?`)) {
        alert(`Deleting ${selected.length} item(s)...`);
    }
}

// Initialize on page load
document.addEventListener('DOMContentLoaded', function() {
    // Get initial page size from selector
    const pageSizeSelector = document.getElementById('pageSizeSelector');
    if (pageSizeSelector) {
        currentPageSize = parseInt(pageSizeSelector.value);
    }
    
    // Load initial data via AJAX
    loadKnowledgeItems(1);
    
    // Select all functionality
    document.getElementById('selectAll')?.addEventListener('change', function() {
        document.querySelectorAll('.row-checkbox').forEach(checkbox => {
            checkbox.checked = this.checked;
        });
    });
    
    // Close modal when clicking outside
    window.onclick = function(event) {
        const modal = document.getElementById('archiveModal');
        if (event.target === modal) {
            closeArchiveModal();
        }
    };
    
    // View Toggle (Table/Grid)
    document.querySelectorAll('.view-btn').forEach(btn => {
        btn.addEventListener('click', function() {
            document.querySelectorAll('.view-btn').forEach(b => b.classList.remove('active'));
            this.classList.add('active');
            alert('View mode: ' + this.dataset.view);
        });
    });
});
