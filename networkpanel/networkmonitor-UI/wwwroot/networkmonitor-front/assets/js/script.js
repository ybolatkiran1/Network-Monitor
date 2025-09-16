// Modern Network Monitoring Panel JavaScript
class NetworkMonitorPanel {
    constructor() {
        this.currentPage = 'dashboard';
        this.isLoggedIn = false;
        this.init();
    }

    init() {
        this.setupEventListeners();
        this.updateCurrentTime();
        this.setupCharts();
        this.setupSidebarToggle();
        this.showPage('dashboard');
        
        // Initialize user details page if we're on it
        this.initializeUserDetailsPage();
        
        // Auto-update time every second
        setInterval(() => this.updateCurrentTime(), 1000);
    }

    setupEventListeners() {
        // Login form
        const loginForm = document.getElementById('loginForm');
        if (loginForm) {
            loginForm.addEventListener('submit', (e) => this.handleLogin(e));
        }

        // Register form
        const registerForm = document.getElementById('registerForm');
        if (registerForm) {
            registerForm.addEventListener('submit', (e) => this.handleRegister(e));
        }

        // Device search
        const deviceSearch = document.getElementById('deviceSearch');
        if (deviceSearch) {
            deviceSearch.addEventListener('input', (e) => this.filterDevices(e.target.value));
        }

        // Status filter
        const statusFilter = document.getElementById('statusFilter');
        if (statusFilter) {
            statusFilter.addEventListener('change', (e) => this.filterDevicesByStatus(e.target.value));
        }

        // Log type filter
        const logTypeFilter = document.getElementById('logTypeFilter');
        if (logTypeFilter) {
            logTypeFilter.addEventListener('change', (e) => this.filterLogsByType(e.target.value));
        }
    }

    setupSidebarToggle() {
        const sidebarToggle = document.getElementById('sidebarToggle');
        const sidebar = document.getElementById('sidebar');
        const mainContent = document.getElementById('mainContent');

        if (sidebarToggle && sidebar && mainContent) {
            sidebarToggle.addEventListener('click', () => {
                sidebar.classList.toggle('show');
            });

            // Close sidebar when clicking outside on mobile
            document.addEventListener('click', (e) => {
                if (window.innerWidth <= 768) {
                    if (!sidebar.contains(e.target) && !sidebarToggle.contains(e.target)) {
                        sidebar.classList.remove('show');
                    }
                }
            });
        }
    }

    updateCurrentTime() {
        const currentTimeElement = document.getElementById('currentTime');
        if (currentTimeElement) {
            const now = new Date();
            const timeString = now.toLocaleTimeString('tr-TR', {
                hour: '2-digit',
                minute: '2-digit',
                second: '2-digit'
            });
            currentTimeElement.textContent = timeString;
        }
    }

    setupCharts() {
        // Network Traffic Chart
        const networkChartCanvas = document.getElementById('networkChart');
        if (networkChartCanvas) {
            const ctx = networkChartCanvas.getContext('2d');
            
            // Sample data for the last 24 hours
            const labels = [];
            const data = [];
            
            for (let i = 23; i >= 0; i--) {
                const time = new Date();
                time.setHours(time.getHours() - i);
                labels.push(time.getHours() + ':00');
                data.push(Math.floor(Math.random() * 100) + 20);
            }

            new Chart(ctx, {
                type: 'line',
                data: {
                    labels: labels,
                    datasets: [{
                        label: 'Ağ Trafiği (Mbps)',
                        data: data,
                        borderColor: '#6366f1',
                        backgroundColor: 'rgba(99, 102, 241, 0.1)',
                        borderWidth: 3,
                        fill: true,
                        tension: 0.4,
                        pointBackgroundColor: '#6366f1',
                        pointBorderColor: '#ffffff',
                        pointBorderWidth: 2,
                        pointRadius: 4
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: {
                        legend: {
                            labels: {
                                color: '#f8fafc',
                                font: {
                                    size: 12
                                }
                            }
                        }
                    },
                    scales: {
                        x: {
                            grid: {
                                color: 'rgba(148, 163, 184, 0.1)'
                            },
                            ticks: {
                                color: '#94a3b8',
                                maxTicksLimit: 8
                            }
                        },
                        y: {
                            grid: {
                                color: 'rgba(148, 163, 184, 0.1)'
                            },
                            ticks: {
                                color: '#94a3b8'
                            }
                        }
                    }
                }
            });
        }
    }

    showPage(pageName) {
        // Hide all pages
        const pages = document.querySelectorAll('.page');
        pages.forEach(page => {
            page.style.display = 'none';
        });

        // Show selected page
        const targetPage = document.getElementById(pageName + 'Page');
        if (targetPage) {
            targetPage.style.display = 'block';
            this.currentPage = pageName;
        }

        // Update sidebar active state
        this.updateSidebarActiveState(pageName);

        // Update page title
        this.updatePageTitle(pageName);

        // Load page-specific content
        this.loadPageContent(pageName);
    }

    updateSidebarActiveState(pageName) {
        const navLinks = document.querySelectorAll('.sidebar .nav-link');
        navLinks.forEach(link => {
            link.classList.remove('active');
            if (link.getAttribute('onclick')?.includes(pageName)) {
                link.classList.add('active');
            }
        });
    }

    updatePageTitle(pageName) {
        const pageTitles = {
            'dashboard': 'Ana Panel',
            'devices': 'Cihaz Yönetimi',
            'myDevices': 'Cihazlarım',
            'users': 'Kullanıcı Yönetimi',
            'logs': 'Log Yönetimi',
            'monitoring': 'Canlı İzleme',
            'settings': 'Ayarlar',
            'profile': 'Profil'
        };

        const titleElement = document.querySelector('.page-title');
        if (titleElement && pageTitles[pageName]) {
            titleElement.textContent = pageTitles[pageName];
        }
    }

    loadPageContent(pageName) {
        switch (pageName) {
            case 'dashboard':
                this.loadDashboardData();
                break;
            case 'devices':
                this.loadDevicesData();
                break;
            case 'users':
                this.loadUsersData();
                break;
            case 'logs':
                this.loadLogsData();
                break;
            case 'monitoring':
                this.startMonitoring();
                break;
        }
    }

    loadDashboardData() {
        // Simulate real-time data updates
        this.updateDashboardStats();
        
        // Start real-time updates
        this.dashboardInterval = setInterval(() => {
            this.updateDashboardStats();
        }, 30000); // Update every 30 seconds
    }

    updateDashboardStats() {
        // Simulate real-time stat updates
        const statNumbers = document.querySelectorAll('.stat-number');
        statNumbers.forEach(stat => {
            if (stat.textContent.includes('24')) {
                const currentValue = parseInt(stat.textContent);
                const newValue = currentValue + Math.floor(Math.random() * 3) - 1;
                if (newValue >= 20 && newValue <= 30) {
                    stat.textContent = newValue;
                }
            }
        });
    }

    loadDevicesData() {
        // Simulate loading devices data
        this.simulateDeviceStatusUpdates();
    }

    simulateDeviceStatusUpdates() {
        // Simulate device status changes
        setInterval(() => {
            const statusIndicators = document.querySelectorAll('.status-indicator');
            statusIndicators.forEach(indicator => {
                if (Math.random() < 0.1) { // 10% chance to change status
                    const currentClass = indicator.className;
                    const newClass = currentClass.includes('online') ? 'status-warning' : 'status-online';
                    indicator.className = `status-indicator ${newClass}`;
                }
            });
        }, 10000); // Check every 10 seconds
    }

    loadUsersData() {
        // Load users data (placeholder for future API integration)
        console.log('Loading users data...');
        
        // Add click event listeners for user detail buttons
        this.setupUserDetailButtons();
    }
    
    setupUserDetailButtons() {
        const detailButtons = document.querySelectorAll('.btn-outline-info[title="Detaylar"]');
        detailButtons.forEach(button => {
            button.addEventListener('click', function(e) {
                // Add loading state
                const originalText = this.innerHTML;
                this.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Yükleniyor...';
                this.disabled = true;
                
                // Simulate loading delay
                setTimeout(() => {
                    this.innerHTML = originalText;
                    this.disabled = false;
                }, 1000);
            });
        });
    }

    loadLogsData() {
        // Load logs data (placeholder for future API integration)
        console.log('Loading logs data...');
    }

    startMonitoring() {
        // Start real-time monitoring
        this.monitoringInterval = setInterval(() => {
            this.updateMonitoringData();
        }, 5000); // Update every 5 seconds
    }

    updateMonitoringData() {
        // Simulate real-time monitoring updates
        const deviceCards = document.querySelectorAll('.device-status-card');
        deviceCards.forEach(card => {
            if (Math.random() < 0.05) { // 5% chance to change status
                const currentClass = card.className;
                if (currentClass.includes('device-online')) {
                    card.className = 'device-status-card device-warning';
                    card.querySelector('.device-status').textContent = 'High Latency';
                } else if (currentClass.includes('device-warning')) {
                    card.className = 'device-status-card device-online';
                    card.querySelector('.device-status').textContent = 'Online';
                }
            }
        });
    }

    filterDevices(searchTerm) {
        const deviceRows = document.querySelectorAll('#deviceTableBody tr');
        deviceRows.forEach(row => {
            const deviceName = row.querySelector('td:nth-child(2)')?.textContent.toLowerCase();
            const ipAddress = row.querySelector('td:nth-child(3)')?.textContent.toLowerCase();
            
            if (deviceName?.includes(searchTerm.toLowerCase()) || 
                ipAddress?.includes(searchTerm.toLowerCase())) {
                row.style.display = '';
            } else {
                row.style.display = 'none';
            }
        });
    }

    filterDevicesByStatus(status) {
        const deviceRows = document.querySelectorAll('#deviceTableBody tr');
        deviceRows.forEach(row => {
            const statusIndicator = row.querySelector('.status-indicator');
            if (!status || statusIndicator.className.includes(status)) {
                row.style.display = '';
            } else {
                row.style.display = 'none';
            }
        });
    }

    filterLogsByType(logType) {
        const logItems = document.querySelectorAll('.log-item');
        logItems.forEach(item => {
            const badge = item.querySelector('.badge');
            if (!logType || badge.textContent.toLowerCase() === logType.toLowerCase()) {
                item.style.display = '';
            } else {
                item.style.display = 'none';
            }
        });
    }

    handleLogin(e) {
        e.preventDefault();
        const username = document.getElementById('username').value;
        const password = document.getElementById('password').value;
        const remember = document.getElementById('remember').checked;

        // Simulate login validation
        if (username && password) {
            this.isLoggedIn = true;
            this.showPage('dashboard');
            
            // Update user display
            const currentUserElement = document.getElementById('currentUser');
            if (currentUserElement) {
                currentUserElement.textContent = username;
            }

            // Show success message
            this.showNotification('Giriş başarılı!', 'success');
        } else {
            this.showNotification('Kullanıcı adı ve şifre gerekli!', 'error');
        }
    }

    handleRegister(e) {
        e.preventDefault();
        const username = document.getElementById('regUsername').value;
        const email = document.getElementById('regEmail').value;
        const password = document.getElementById('regPassword').value;
        const passwordConfirm = document.getElementById('regPasswordConfirm').value;

        // Simulate registration validation
        if (username && email && password && password === passwordConfirm) {
            this.showNotification('Kayıt başarılı! Giriş yapabilirsiniz.', 'success');
            this.showPage('login');
        } else if (password !== passwordConfirm) {
            this.showNotification('Şifreler eşleşmiyor!', 'error');
        } else {
            this.showNotification('Tüm alanları doldurun!', 'error');
        }
    }

    showNotification(message, type = 'info') {
        // Create notification element
        const notification = document.createElement('div');
        notification.className = `alert alert-${type === 'error' ? 'danger' : type} alert-dismissible fade show position-fixed`;
        notification.style.cssText = 'top: 20px; right: 20px; z-index: 9999; min-width: 300px;';
        notification.innerHTML = `
            ${message}
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        `;

        // Add to page
        document.body.appendChild(notification);

        // Auto-remove after 5 seconds
        setTimeout(() => {
            if (notification.parentNode) {
                notification.remove();
            }
        }, 5000);
    }

    // Device management functions
    pingDevice(ipAddress) {
        this.showNotification(`Pinging ${ipAddress}...`, 'info');
        
        // Simulate ping response
        setTimeout(() => {
            const responseTime = Math.floor(Math.random() * 100) + 10;
            this.showNotification(`${ipAddress} ping: ${responseTime}ms`, 'success');
        }, 2000);
    }

    showDeviceDetail(deviceId) {
        this.showNotification(`Cihaz detayları yükleniyor... (ID: ${deviceId})`, 'info');
    }

    deleteDevice(deviceId) {
        if (confirm('Bu cihazı silmek istediğinizden emin misiniz?')) {
            this.showNotification(`Cihaz siliniyor... (ID: ${deviceId})`, 'info');
            
            // Simulate deletion
            setTimeout(() => {
                this.showNotification('Cihaz başarıyla silindi!', 'success');
            }, 1000);
        }
    }

    refreshDevices() {
        this.showNotification('Cihaz listesi yenileniyor...', 'info');
        
        // Simulate refresh
        setTimeout(() => {
            this.showNotification('Cihaz listesi güncellendi!', 'success');
        }, 1500);
    }

    logout() {
        if (confirm('Çıkış yapmak istediğinizden emin misiniz?')) {
            this.isLoggedIn = false;
            this.showPage('login');
            
            // Clear intervals
            if (this.dashboardInterval) clearInterval(this.dashboardInterval);
            if (this.monitoringInterval) clearInterval(this.monitoringInterval);
            
            this.showNotification('Başarıyla çıkış yapıldı!', 'success');
        }
    }

    // Utility functions
    formatDate(date) {
        return new Intl.DateTimeFormat('tr-TR', {
            year: 'numeric',
            month: 'long',
            day: 'numeric',
            hour: '2-digit',
            minute: '2-digit'
        }).format(date);
    }
    
    // User Details specific functions
    initializeUserDetailsPage() {
        if (document.querySelector('.user-profile-avatar')) {
            this.setupUserProfileAnimations();
            this.setupQuickActions();
        }
    }
    
    setupUserProfileAnimations() {
        const avatar = document.querySelector('.user-profile-avatar');
        if (avatar) {
            avatar.addEventListener('mouseenter', function() {
                this.style.transform = 'scale(1.1) rotate(5deg)';
            });
            
            avatar.addEventListener('mouseleave', function() {
                this.style.transform = 'scale(1) rotate(0deg)';
            });
        }
        
        // Add pulse animation to stat cards
        const statCards = document.querySelectorAll('.stat-card');
        statCards.forEach((card, index) => {
            setTimeout(() => {
                card.style.opacity = '0';
                card.style.transform = 'translateY(20px)';
                
                setTimeout(() => {
                    card.style.transition = 'all 0.6s ease';
                    card.style.opacity = '1';
                    card.style.transform = 'translateY(0)';
                }, 100);
            }, index * 200);
        });
    }
    
    setupQuickActions() {
        const quickActionButtons = document.querySelectorAll('.quick-actions .btn');
        quickActionButtons.forEach(button => {
            button.addEventListener('click', function(e) {
                // Add ripple effect
                const ripple = document.createElement('span');
                const rect = this.getBoundingClientRect();
                const size = Math.max(rect.width, rect.height);
                const x = e.clientX - rect.left - size / 2;
                const y = e.clientY - rect.top - size / 2;
                
                ripple.style.cssText = `
                    position: absolute;
                    width: ${size}px;
                    height: ${size}px;
                    left: ${x}px;
                    top: ${y}px;
                    background: rgba(255, 255, 255, 0.3);
                    border-radius: 50%;
                    transform: scale(0);
                    animation: ripple 0.6s linear;
                    pointer-events: none;
                `;
                
                this.style.position = 'relative';
                this.style.overflow = 'hidden';
                this.appendChild(ripple);
                
                setTimeout(() => {
                    ripple.remove();
                }, 600);
            });
        });
    }

    formatBytes(bytes) {
        if (bytes === 0) return '0 Bytes';
        const k = 1024;
        const sizes = ['Bytes', 'KB', 'MB', 'GB', 'TB'];
        const i = Math.floor(Math.log(bytes) / Math.log(k));
        return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
    }

    // Cleanup function
    cleanup() {
        if (this.dashboardInterval) clearInterval(this.dashboardInterval);
        if (this.monitoringInterval) clearInterval(this.monitoringInterval);
    }
}

// Initialize the panel when DOM is loaded
document.addEventListener('DOMContentLoaded', () => {
    window.networkPanel = new NetworkMonitorPanel();
});

// Cleanup on page unload
window.addEventListener('beforeunload', () => {
    if (window.networkPanel) {
        window.networkPanel.cleanup();
    }
});

// Global functions for onclick handlers
function showPage(pageName) {
    if (window.networkPanel) {
        window.networkPanel.showPage(pageName);
    }
}

function logout() {
    if (window.networkPanel) {
        window.networkPanel.logout();
    }
}

function pingDevice(ipAddress) {
    if (window.networkPanel) {
        window.networkPanel.pingDevice(ipAddress);
    }
}

function showDeviceDetail(deviceId) {
    if (window.networkPanel) {
        window.networkPanel.showDeviceDetail(deviceId);
    }
}

function deleteDevice(deviceId) {
    if (window.networkPanel) {
        window.networkPanel.deleteDevice(deviceId);
    }
}

function refreshDevices() {
    if (window.networkPanel) {
        window.networkPanel.refreshDevices();
    }
}
