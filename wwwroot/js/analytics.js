// Admin Analytics Dashboard JavaScript

document.addEventListener('DOMContentLoaded', function() {
    console.log('Analytics script loaded');
    console.log('Chart.js available:', typeof Chart !== 'undefined');
    initializeCharts();
});

function initializeCharts() {
    // Get data from server
    const data = window.analyticsData || {
        userGrowth: [],
        categoryDistribution: [],
        weeklyActivity: [],
        weeklyRevenue: []
    };

    console.log('Initializing charts with data:', data);

    // User Growth Chart
    const userGrowthCtx = document.getElementById('userGrowthChart');
    if (userGrowthCtx) {
        console.log('User Growth Chart element found');
        
        // Use actual data or fallback
        let labels, values;
        if (data.userGrowth && data.userGrowth.length > 0) {
            labels = data.userGrowth.map(d => d.Month || d.month);
            values = data.userGrowth.map(d => d.UserCount || d.userCount);
        } else {
            // Fallback data - show empty state
            labels = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
            values = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        }
        
        new Chart(userGrowthCtx, {
            type: 'line',
            data: {
                labels: labels,
                datasets: [{
                    label: 'Total Users',
                    data: values,
                    borderColor: '#ff9a00',
                    backgroundColor: 'rgba(255, 154, 0, 0.1)',
                    tension: 0.4,
                    fill: true,
                    borderWidth: 3,
                    pointBackgroundColor: '#ff9a00',
                    pointBorderColor: '#fff',
                    pointBorderWidth: 2,
                    pointRadius: 5,
                    pointHoverRadius: 7
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: {
                        display: false
                    },
                    tooltip: {
                        backgroundColor: 'rgba(0, 0, 0, 0.8)',
                        padding: 12,
                        titleFont: {
                            size: 14,
                            weight: 'bold'
                        },
                        bodyFont: {
                            size: 13
                        },
                        cornerRadius: 8
                    }
                },
                scales: {
                    y: {
                        beginAtZero: true,
                        grid: {
                            color: 'rgba(0, 0, 0, 0.05)'
                        },
                        ticks: {
                            font: {
                                size: 12
                            },
                            precision: 0
                        }
                    },
                    x: {
                        grid: {
                            display: false
                        },
                        ticks: {
                            font: {
                                size: 12
                            }
                        }
                    }
                }
            }
        });
        console.log('User Growth Chart created');
    }

    // Knowledge Items by Category Chart
    const categoryChartCtx = document.getElementById('categoryChart');
    if (categoryChartCtx) {
        console.log('Category Chart element found');
        
        let labels, values;
        if (data.categoryDistribution && data.categoryDistribution.length > 0) {
            labels = data.categoryDistribution.map(d => d.CategoryName || d.categoryName);
            values = data.categoryDistribution.map(d => d.ItemCount || d.itemCount);
        } else {
            // Fallback data
            labels = ['No Categories'];
            values = [0];
        }
        
        // Generate colors for categories
        const colors = [
            '#ff9a00', '#4CAF50', '#2196F3', '#9C27B0', 
            '#FF5722', '#607D8B', '#FFC107', '#E91E63'
        ];
        
        new Chart(categoryChartCtx, {
            type: 'doughnut',
            data: {
                labels: labels,
                datasets: [{
                    data: values,
                    backgroundColor: colors.slice(0, labels.length),
                    borderWidth: 0,
                    hoverOffset: 10
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: {
                        position: 'bottom',
                        labels: {
                            padding: 15,
                            font: {
                                size: 12
                            },
                            usePointStyle: true,
                            pointStyle: 'circle'
                        }
                    },
                    tooltip: {
                        backgroundColor: 'rgba(0, 0, 0, 0.8)',
                        padding: 12,
                        cornerRadius: 8,
                        callbacks: {
                            label: function(context) {
                                const label = context.label || '';
                                const value = context.parsed || 0;
                                const total = context.dataset.data.reduce((a, b) => a + b, 0);
                                const percentage = total > 0 ? ((value / total) * 100).toFixed(1) : 0;
                                return `${label}: ${value} (${percentage}%)`;
                            }
                        }
                    }
                }
            }
        });
        console.log('Category Chart created');
    }

    // Activity Timeline Chart
    const activityChartCtx = document.getElementById('activityChart');
    if (activityChartCtx) {
        console.log('Activity Chart element found');
        
        let labels, downloads, bookmarks, views;
        if (data.weeklyActivity && data.weeklyActivity.length > 0) {
            labels = data.weeklyActivity.map(d => d.Day || d.day);
            downloads = data.weeklyActivity.map(d => d.Downloads || d.downloads || 0);
            bookmarks = data.weeklyActivity.map(d => d.Bookmarks || d.bookmarks || 0);
            views = data.weeklyActivity.map(d => d.Views || d.views || 0);
        } else {
            // Fallback data
            labels = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];
            downloads = [0, 0, 0, 0, 0, 0, 0];
            bookmarks = [0, 0, 0, 0, 0, 0, 0];
            views = [0, 0, 0, 0, 0, 0, 0];
        }
        
        new Chart(activityChartCtx, {
            type: 'bar',
            data: {
                labels: labels,
                datasets: [
                    {
                        label: 'Downloads',
                        data: downloads,
                        backgroundColor: '#ff9a00',
                        borderRadius: 8,
                        borderSkipped: false
                    },
                    {
                        label: 'Bookmarks',
                        data: bookmarks,
                        backgroundColor: '#4CAF50',
                        borderRadius: 8,
                        borderSkipped: false
                    },
                    {
                        label: 'Views',
                        data: views,
                        backgroundColor: '#2196F3',
                        borderRadius: 8,
                        borderSkipped: false
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: {
                        position: 'top',
                        labels: {
                            padding: 15,
                            font: {
                                size: 12
                            },
                            usePointStyle: true,
                            pointStyle: 'circle'
                        }
                    },
                    tooltip: {
                        backgroundColor: 'rgba(0, 0, 0, 0.8)',
                        padding: 12,
                        cornerRadius: 8
                    }
                },
                scales: {
                    y: {
                        beginAtZero: true,
                        grid: {
                            color: 'rgba(0, 0, 0, 0.05)'
                        },
                        ticks: {
                            font: {
                                size: 12
                            },
                            precision: 0
                        }
                    },
                    x: {
                        grid: {
                            display: false
                        },
                        ticks: {
                            font: {
                                size: 12
                            }
                        }
                    }
                }
            }
        });
        console.log('Activity Chart created');
    }

    // Subscription Revenue Chart
    const revenueChartCtx = document.getElementById('revenueChart');
    if (revenueChartCtx) {
        console.log('Revenue Chart element found');
        
        let labels, values;
        if (data.weeklyRevenue && data.weeklyRevenue.length > 0) {
            labels = data.weeklyRevenue.map(d => d.Week || d.week);
            values = data.weeklyRevenue.map(d => d.Revenue || d.revenue || 0);
        } else {
            // Fallback data
            labels = ['Week 1', 'Week 2', 'Week 3', 'Week 4'];
            values = [0, 0, 0, 0];
        }
        
        new Chart(revenueChartCtx, {
            type: 'line',
            data: {
                labels: labels,
                datasets: [{
                    label: 'Revenue (₱)',
                    data: values,
                    borderColor: '#4CAF50',
                    backgroundColor: 'rgba(76, 175, 80, 0.1)',
                    tension: 0.4,
                    fill: true,
                    borderWidth: 3,
                    pointBackgroundColor: '#4CAF50',
                    pointBorderColor: '#fff',
                    pointBorderWidth: 2,
                    pointRadius: 6,
                    pointHoverRadius: 8
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: {
                        display: false
                    },
                    tooltip: {
                        backgroundColor: 'rgba(0, 0, 0, 0.8)',
                        padding: 12,
                        cornerRadius: 8,
                        callbacks: {
                            label: function(context) {
                                return 'Revenue: ₱' + context.parsed.y.toLocaleString();
                            }
                        }
                    }
                },
                scales: {
                    y: {
                        beginAtZero: true,
                        grid: {
                            color: 'rgba(0, 0, 0, 0.05)'
                        },
                        ticks: {
                            font: {
                                size: 12
                            },
                            callback: function(value) {
                                return '₱' + value.toLocaleString();
                            }
                        }
                    },
                    x: {
                        grid: {
                            display: false
                        },
                        ticks: {
                            font: {
                                size: 12
                            }
                        }
                    }
                }
            }
        });
        console.log('Revenue Chart created');
    }
    
    console.log('All charts initialized');
}

// Refresh analytics data
function refreshAnalytics() {
    console.log('Refreshing analytics data...');
    location.reload();
}
