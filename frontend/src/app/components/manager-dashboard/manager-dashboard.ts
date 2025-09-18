import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../services/auth.service';
import { ManagerService, ManagerRequest, ManagerStats } from '../../services/manager.service';

@Component({
  selector: 'app-manager-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './manager-dashboard.html',
  styleUrl: './manager-dashboard.css'
})
export class ManagerDashboard implements OnInit {
  activeSection: string = 'dashboard';
  
  // Make Math available in template
  Math = Math;
  
  stats: ManagerStats = {
    pendingRequests: 0,
    approvedRequests: 0,
    returnedRequests: 0,
    totalRequests: 0
  };

  requests: ManagerRequest[] = [];
  filteredRequests: ManagerRequest[] = [];
  paginatedRequests: ManagerRequest[] = [];
  selectedStatus: string = '';
  
  // Pagination properties
  currentPage: number = 1;
  itemsPerPage: number = 5;
  totalPages: number = 0;

  // Modal properties
  isModalOpen: boolean = false;
  currentRequestId: number = 0;
  currentAction: string = '';
  modalComments: string = '';
  isProcessing: boolean = false; // Corrected: Single declaration

  constructor(
    private authService: AuthService,
    private managerService: ManagerService
  ) {}

  ngOnInit(): void {
    this.loadDashboardData();
  }

  loadDashboardData(): void {
    // Load all request history (includes all statuses)
    this.managerService.getRequestHistory().subscribe({
      next: (allRequests) => {
        this.requests = allRequests;
        this.filteredRequests = [...this.requests];
        this.updateStats(); // Calculate stats from the loaded requests
        this.updatePagination();
        console.log('All requests loaded:', allRequests);
      },
      error: (error) => {
        console.error('Error loading request history:', error);
        // Fallback to assigned and returned requests only
        this.loadAssignedAndReturnedRequests();
      }
    });
  }

  private loadAssignedAndReturnedRequests(): void {
    this.managerService.getAssignedRequests().subscribe({
      next: (assignedRequests) => {
        this.managerService.getReturnedRequests().subscribe({
          next: (returnedRequests) => {
            this.requests = [...assignedRequests, ...returnedRequests];
            this.filteredRequests = [...this.requests];
            this.updatePagination();
          },
          error: (error) => {
            console.error('Error loading returned requests:', error);
            this.requests = assignedRequests;
            this.filteredRequests = [...this.requests];
            this.updatePagination();
          }
        });
      },
      error: (error) => {
        console.error('Error loading assigned requests:', error);
      }
    });
  }

  setActiveSection(section: string): void {
    this.activeSection = section;
  }

  signOut(): void {
    if (confirm('Are you sure you want to sign out?')) {
      this.authService.logout();
    }
  }

  getUserName(): string {
    return this.authService.getUserName() || 'Manager User';
  }

  getUserInitials(): string {
    const name = this.getUserName();
    const parts = name.split(' ');
    if (parts.length >= 2) {
      return (parts[0][0] + parts[1][0]).toUpperCase();
    }
    return name.substring(0, 2).toUpperCase();
  }

  getDisplayStatus(status: string): string {
    switch (status) {
      case 'InReview':
        return 'Pending Review';
      case 'Approved':
        return 'Approved';
      case 'Rejected':
        return 'Rejected';
      case 'ReturnedToEmployee':
        return 'Returned to Employee';
      case 'ReturnedToManager':
        return 'Returned to Manager';
      case 'AssignedToTravelAdmin':
        return 'Assigned to Travel Admin';
      case 'BookingInProgress':
        return 'Booking in Progress';
      case 'BookingCompleted':
        return 'Booking Completed';
      case 'Completed':
        return 'Completed';
      default:
        return status.replace(/([A-Z])/g, ' $1').trim();
    }
  }

  filterRequests(): void {
    if (this.selectedStatus) {
      this.filteredRequests = this.requests.filter(
        request => request.status === this.selectedStatus
      );
    } else {
      this.filteredRequests = [...this.requests];
    }
    this.currentPage = 1;
    this.updatePagination();
  }

  updatePagination(): void {
    this.totalPages = Math.ceil(this.filteredRequests.length / this.itemsPerPage);
    const startIndex = (this.currentPage - 1) * this.itemsPerPage;
    const endIndex = startIndex + this.itemsPerPage;
    this.paginatedRequests = this.filteredRequests.slice(startIndex, endIndex);
  }

  goToPage(page: number): void {
    if (page >= 1 && page <= this.totalPages) {
      this.currentPage = page;
      this.updatePagination();
    }
  }

  getPageNumbers(): number[] {
    const pages: number[] = [];
    const maxVisiblePages = 5;
    let startPage = Math.max(1, this.currentPage - Math.floor(maxVisiblePages / 2));
    let endPage = Math.min(this.totalPages, startPage + maxVisiblePages - 1);
    
    if (endPage - startPage + 1 < maxVisiblePages) {
      startPage = Math.max(1, endPage - maxVisiblePages + 1);
    }
    
    for (let i = startPage; i <= endPage; i++) {
      pages.push(i);
    }
    return pages;
  }

  openActionModal(requestId: number, action: string): void {
    this.currentRequestId = requestId;
    this.currentAction = action;
    this.modalComments = '';
    this.isModalOpen = true;
  }

  closeModal(): void {
    this.isModalOpen = false;
    this.currentRequestId = 0;
    this.currentAction = '';
    this.modalComments = '';
  }

  getModalTitle(): string {
    switch (this.currentAction) {
      case 'approve':
        return 'Approve Request';
      case 'disapprove':
        return 'Disapprove Request';
      case 'return':
        return 'Return Request to Employee';
      default:
        return 'Action Request';
    }
  }

  getActionButtonText(): string {
    switch (this.currentAction) {
      case 'approve':
        return 'Approve';
      case 'disapprove':
        return 'Disapprove';
      case 'return':
        return 'Return';
      default:
        return 'Submit';
    }
  }

  submitAction(): void {
    if (!this.modalComments.trim()) {
      alert('Comments are required');
      return;
    }

    this.isProcessing = true; // Set processing state

    let actionObservable;

    switch (this.currentAction) {
      case 'approve':
        actionObservable = this.managerService.approveRequest(this.currentRequestId, this.modalComments);
        break;
      case 'disapprove':
        actionObservable = this.managerService.disapproveRequest(this.currentRequestId, this.modalComments);
        break;
      case 'return':
        actionObservable = this.managerService.returnToEmployee(this.currentRequestId, this.modalComments);
        break;
      default:
        this.isProcessing = false; // Reset if no action
        return;
    }

    actionObservable.subscribe({
      next: (response) => {
        if (response.success) {
          alert(response.message);
          this.loadDashboardData(); // Reload data
          this.closeModal();
        } else {
          alert(`Error: ${response.message}`);
        }
        this.isProcessing = false; // Reset processing state on success
      },
      error: (error) => {
        console.error('Error performing action:', error);
        alert('An error occurred while performing the action');
        this.isProcessing = false; // Reset processing state on error
      }
    });
  }


// Add these methods to your ManagerDashboard class

trackByRequestId(index: number, request: ManagerRequest): number {
  return request.id;
}

formatDate(date: Date | string): string {
  if (!date) return '';
  const d = new Date(date);
  return d.toLocaleDateString('en-US', {
    year: 'numeric',
    month: 'short',
    day: '2-digit'
  });
}

// Remove the transformedRequests getter since it's not needed anymore

  // Helper method to transform requests to match the HTML template
  get transformedRequests() {
    return this.filteredRequests.map(req => ({
      id: req.id.toString(),
      employee: req.employeeName,
      project: req.projectName,
      bookingType: req.bookingType,
      dateSubmitted: this.formatDate(req.createdAt),
      status: req.status
    }));
  }

  private updateStats(): void {
    this.stats.totalRequests = this.requests.length;
    this.stats.pendingRequests = this.requests.filter(r => r.status === 'InReview').length;
    this.stats.approvedRequests = this.requests.filter(r => r.status === 'Approved').length;
    this.stats.returnedRequests = this.requests.filter(r => r.status === 'ReturnedToEmployee').length;
  }
}