import { Component, ViewChild, ElementRef, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { TravelAdminService, TravelAdminDashboardStats } from '../../services/travel-admin.service';
import { TravelAdminRequestDto } from '../../shared/dtos';

interface TravelRequest {
  id: number;
  employee: string;
  manager: string | undefined;
  bookingType: string;
  approvedDate: string;
  status: string;
  backendStatus: string;
}

interface Stats {
  unassignedRequests: number;
  assignedRequests: number;
  inProgressRequests: number;
  completedRequests: number;
  totalRequests: number;
}

@Component({
  selector: 'app-travel-admin-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './travel-admin-dashboard.html',
  styleUrls: ['./travel-admin-dashboard.css']
})
export class TravelAdminDashboard implements OnInit {
  activeSection: string = 'dashboard';
  Math = Math;
  stats: Stats = {
    unassignedRequests: 0,
    assignedRequests: 0,
    inProgressRequests: 0,
    completedRequests: 0,
    totalRequests: 0
  };

  requests: TravelRequest[] = [];
  historyRequests: TravelRequest[] = [];
  filteredRequests: TravelRequest[] = [];
  paginatedRequests: TravelRequest[] = [];
  paginatedManagementRequests: TravelRequest[] = [];
  paginatedHistoryRequests: TravelRequest[] = [];
  selectedStatus: string = 'All Requests';

  // Pagination properties
  currentPage: number = 1;
  itemsPerPage: number = 5;
  totalPages: number = 0;
  managementCurrentPage: number = 1;
  managementTotalPages: number = 0;
  historyCurrentPage: number = 1;
  historyTotalPages: number = 0;

  // Modal properties
  isModalOpen: boolean = false;
  currentRequestId: number = 0;
  currentAction: string = '';
  modalComments: string = '';
  uploadedFiles: File[] = [];
  isLoading: boolean = false;

  @ViewChild('fileInput') fileInput!: ElementRef<HTMLInputElement>;

  constructor(
    private authService: AuthService,
    private travelAdminService: TravelAdminService
  ) {}

  ngOnInit(): void {
    this.loadDashboardData();
    this.loadHistoryData();
  }

  loadHistoryData(): void {
    this.travelAdminService.getHistoryRequests().subscribe({
      next: (historyRequests) => {
        this.historyRequests = historyRequests.map(req => this.mapToDisplayRequest(req));
        this.historyTotalPages = Math.ceil(this.historyRequests.length / this.itemsPerPage);
        this.applyHistoryPagination();
      },
      error: (error) => {
        console.error('Error loading history requests:', error);
      }
    });
  }

  loadDashboardData(): void {
    this.isLoading = true;
    // Load all requests (both unassigned and assigned)
    this.loadAllRequests();
  }

  loadAllRequests(): void {
    // Load unassigned requests
    this.travelAdminService.getUnassignedRequests().subscribe({
      next: (unassignedRequests) => {
        console.log('Unassigned Requests:', unassignedRequests);
        // Load my assigned requests
        this.travelAdminService.getMyRequests().subscribe({
          next: (myRequests) => {
            console.log('My Requests:', myRequests);
            // Combine both lists and convert to display format
            const allRequests = [...unassignedRequests, ...myRequests];
            this.requests = allRequests.map(req => this.mapToDisplayRequest(req));
            this.filteredRequests = [...this.requests];
            this.totalPages = Math.ceil(this.filteredRequests.length / this.itemsPerPage);
            this.applyPagination();

            this.managementTotalPages = Math.ceil(this.filteredRequests.length / this.itemsPerPage);
            this.applyManagementPagination();

            this.historyTotalPages = Math.ceil(this.requests.length / this.itemsPerPage);
            this.applyHistoryPagination();

            this.updateStats(); // Calculate stats from the loaded requests

            console.log('All Requests (mapped):', this.requests);
            console.log('Filtered Requests (initial):', this.filteredRequests);
            this.isLoading = false;
          },
          error: (error) => {
            console.error('Error loading my requests:', error);
            this.isLoading = false;
          }
        });
      },
      error: (error) => {
        console.error('Error loading unassigned requests:', error);
        this.isLoading = false;
      }
    });
  }

  updateStats(): void {
    this.stats.totalRequests = this.requests.length;
    this.stats.unassignedRequests = this.requests.filter(r => r.backendStatus === 'Approved').length;
    this.stats.assignedRequests = this.requests.filter(r => r.backendStatus === 'AssignedToTravelAdmin').length;
    this.stats.inProgressRequests = this.requests.filter(r => r.backendStatus === 'BookingInProgress' || r.backendStatus === 'BookingCompleted').length;
    this.stats.completedRequests = this.requests.filter(r => r.backendStatus === 'Completed').length;
  }

  private mapToDisplayRequest(request: TravelAdminRequestDto): TravelRequest {
    const mappedRequest = {
      id: request.id,
      employee: request.employeeName,
      manager: request.managerName, // Use actual manager name
      bookingType: request.bookingType,
      approvedDate: new Date(request.createdAt).toLocaleDateString(),
      status: this.mapBackendStatusToDisplayStatus(request.status),
      backendStatus: request.status
    };
    console.log('Mapped Request:', mappedRequest);
    return mappedRequest;
  }

  private mapBackendStatusToDisplayStatus(backendStatus: string): string {
    switch (backendStatus) {
      case 'Approved': return 'Approved';
      case 'AssignedToTravelAdmin': return 'Assigned';
      case 'BookingInProgress': return 'Booked';
      case 'BookingCompleted': return 'Booked';
      case 'Completed': return 'Completed';
      default: return backendStatus;
    }
  }

  setActiveSection(section: string): void {
    this.activeSection = section;
  }

  filterRequests(): void {
    console.log('Filtering requests. Selected Status:', this.selectedStatus);
    console.log('All requests before filtering:', this.requests);
    if (this.selectedStatus === 'All Requests') {
      this.filteredRequests = [...this.requests];
    } else {
      this.filteredRequests = this.requests.filter(
        request => request.status === this.selectedStatus
      );
    }
    this.currentPage = 1;
    this.totalPages = Math.ceil(this.filteredRequests.length / this.itemsPerPage);
    this.applyPagination();

    this.managementCurrentPage = 1;
    this.managementTotalPages = Math.ceil(this.filteredRequests.length / this.itemsPerPage);
    this.applyManagementPagination();

    console.log('Filtered requests after filtering:', this.filteredRequests);
  }

  applyPagination(): void {
    const startIndex = (this.currentPage - 1) * this.itemsPerPage;
    const endIndex = startIndex + this.itemsPerPage;
    this.paginatedRequests = this.filteredRequests.slice(startIndex, endIndex);
  }

  goToPage(page: number): void {
    if (page >= 1 && page <= this.totalPages) {
      this.currentPage = page;
      this.applyPagination();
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

  applyManagementPagination(): void {
    const startIndex = (this.managementCurrentPage - 1) * this.itemsPerPage;
    const endIndex = startIndex + this.itemsPerPage;
    this.paginatedManagementRequests = this.filteredRequests.slice(startIndex, endIndex);
  }

  goToManagementPage(page: number): void {
    if (page >= 1 && page <= this.managementTotalPages) {
      this.managementCurrentPage = page;
      this.applyManagementPagination();
    }
  }

  getManagementPageNumbers(): number[] {
    const pages: number[] = [];
    const maxVisiblePages = 5;
    let startPage = Math.max(1, this.managementCurrentPage - Math.floor(maxVisiblePages / 2));
    let endPage = Math.min(this.managementTotalPages, startPage + maxVisiblePages - 1);

    if (endPage - startPage + 1 < maxVisiblePages) {
      startPage = Math.max(1, endPage - maxVisiblePages + 1);
    }

    for (let i = startPage; i <= endPage; i++) {
      pages.push(i);
    }
    return pages;
  }

  applyHistoryPagination(): void {
    const startIndex = (this.historyCurrentPage - 1) * this.itemsPerPage;
    const endIndex = startIndex + this.itemsPerPage;
    this.paginatedHistoryRequests = this.historyRequests.slice(startIndex, endIndex);
  }

  goToHistoryPage(page: number): void {
    if (page >= 1 && page <= this.historyTotalPages) {
      this.historyCurrentPage = page;
      this.applyHistoryPagination();
    }
  }

  getHistoryPageNumbers(): number[] {
    const pages: number[] = [];
    const maxVisiblePages = 5;
    let startPage = Math.max(1, this.historyCurrentPage - Math.floor(maxVisiblePages / 2));
    let endPage = Math.min(this.historyTotalPages, startPage + maxVisiblePages - 1);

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
    this.uploadedFiles = [];
    this.isModalOpen = true;
  }

  closeModal(): void {
    this.isModalOpen = false;
    this.currentRequestId = 0;
    this.currentAction = '';
    this.modalComments = '';
    this.uploadedFiles = [];
  }

  triggerFileInput(): void {
    this.fileInput.nativeElement.click();
  }

  onFilesSelected(event: any): void {
    const files = Array.from(event.target.files) as File[];
    this.uploadedFiles.push(...files);
  }

  removeFile(index: number): void {
    this.uploadedFiles.splice(index, 1);
  }

  submitAction(): void {
    if (!this.modalComments.trim()) {
      alert('Comments are required for this action.');
      return;
    }

    this.isLoading = true;

    switch (this.currentAction) {
      case 'book':
        this.handleBookAction();
        break;
      case 'complete':
        this.handleCompleteAction();
        break;
      case 'returnManager':
        this.handleReturnToManagerAction();
        break;
      case 'returnEmployee':
        this.handleReturnToEmployeeAction();
        break;
      default:
        this.isLoading = false;
        alert('Unknown action');
    }
  }

  private handleBookAction(): void {
    if (this.uploadedFiles.length === 0) {
      alert('Please upload tickets/documents for booking.');
      this.isLoading = false;
      return;
    }

    // First take the request if not already assigned
    this.takeRequestIfNeeded().subscribe({
      next: () => {
        // Then upload documents
        this.uploadDocuments();
      },
      error: (error) => {
        console.error('Error taking request:', error);
        this.isLoading = false;
        alert('Error processing request. Please try again.');
      }
    });
  }

  private uploadDocuments(): void {
    let uploadCount = 0;
    const totalUploads = this.uploadedFiles.length;

    this.uploadedFiles.forEach((file, index) => {
      const documentType = this.getDocumentType(file.name);
      
      this.travelAdminService.uploadDocument(this.currentRequestId, file, documentType, this.modalComments).subscribe({
        next: () => {
          uploadCount++;
          if (uploadCount === totalUploads) {
            // All files uploaded successfully
            this.isLoading = false;
            this.closeModal();
            this.loadDashboardData();
            alert('Booking completed successfully!');
          }
        },
        error: (error) => {
          console.error('Error uploading document:', error);
          this.isLoading = false;
          alert('Error uploading documents. Please try again.');
        }
      });
    });
  }

  private getDocumentType(fileName: string): string {
    const extension = fileName.toLowerCase().split('.').pop();
    if (extension === 'pdf' || fileName.toLowerCase().includes('ticket')) {
      return 'Ticket';
    } else if (fileName.toLowerCase().includes('hotel')) {
      return 'Hotel';
    } else if (fileName.toLowerCase().includes('visa')) {
      return 'Visa';
    } else {
      return 'Other';
    }
  }

  private handleCompleteAction(): void {
    this.travelAdminService.completeRequest(this.currentRequestId, this.modalComments).subscribe({
      next: () => {
        this.isLoading = false;
        this.closeModal();
        this.loadDashboardData();
        alert('Request completed successfully!');
      },
      error: (error) => {
        console.error('Error completing request:', error);
        this.isLoading = false;
        alert('Error completing request. Please try again.');
      }
    });
  }

  private handleReturnToManagerAction(): void {
    console.log('Returning to manager - Request ID:', this.currentRequestId);
    console.log('Comments:', this.modalComments);
    console.log('Auth token:', localStorage.getItem('authToken') ? 'Present' : 'Missing');
    
    // First take the request if it's not already assigned
    this.takeRequestIfNeeded().subscribe({
      next: () => {
        // Now return to manager
                this.travelAdminService.returnToManager(this.currentRequestId, this.modalComments).subscribe({
          next: () => {
            this.isLoading = false;
            this.closeModal();
            this.loadDashboardData();
            alert('Request returned to manager successfully!');
          },
          error: (error) => {
            console.error('Error returning to manager:', error);
            this.isLoading = false;
            alert('Error returning request to manager. Please try again.');
          }
        });
      },
      error: (error) => {
        console.error('Error taking request:', error);
        this.isLoading = false;
        alert('Error taking request. Please try again.');
      }
    });
  }

  private handleReturnToEmployeeAction(): void {
    // First take the request if it's not already assigned
    this.takeRequestIfNeeded().subscribe({
      next: () => {
        // Now return to employee
                this.travelAdminService.returnToEmployee(this.currentRequestId, this.modalComments).subscribe({
          next: () => {
            this.isLoading = false;
            this.closeModal();
            this.loadDashboardData();
            alert('Request returned to employee successfully!');
          },
          error: (error) => {
            console.error('Error returning to employee:', error);
            this.isLoading = false;
            alert('Error returning request to employee. Please try again.');
          }
        });
      },
      error: (error) => {
        console.error('Error taking request:', error);
        this.isLoading = false;
        alert('Error taking request. Please try again.');
      }
    });
  }

  private takeRequestIfNeeded(): Observable<any> {
    // Check if the request is already assigned to current user
    const currentRequest = this.requests.find(r => r.id === this.currentRequestId);
    if (currentRequest && currentRequest.status === 'Approved') {
      // Need to take the request first
      return this.travelAdminService.takeRequest(this.currentRequestId, this.modalComments);
    } else {
      // Already assigned, just return success
      return new Observable(observer => {
        observer.next({});
        observer.complete();
      });
    }
  }

  getModalTitle(): string {
    switch (this.currentAction) {
      case 'book': return 'Book Travel Arrangement';
      case 'complete': return 'Complete Request';
      case 'returnManager': return 'Return to Manager';
      case 'returnEmployee': return 'Return to Employee';
      default: return 'Action Request';
    }
  }

  getSubmitButtonText(): string {
    switch (this.currentAction) {
      case 'book': return 'Complete Booking';
      case 'complete': return 'Mark Complete';
      case 'returnManager': return 'Return to Manager';
      case 'returnEmployee': return 'Return to Employee';
      default: return 'Submit';
    }
  }

  showUploadSection(): boolean {
    return this.currentAction === 'book';
  }

  viewBooking(requestId: number): void {
    // Navigate to booking details or show in modal
    console.log(`View booking details for ${requestId}`);
  }

  viewDetails(requestId: number): void {
    // Navigate to full details or show in modal
    console.log(`View full details for ${requestId}`);
  }

  signOut(): void {
    if (confirm('Are you sure you want to sign out?')) {
      this.authService.logout();
    }
  }

  getUserName(): string {
    return this.authService.getUserName() || 'Travel Admin User';
  }

  getUserInitials(): string {
    const name = this.getUserName();
    const parts = name.split(' ');
    if (parts.length >= 2) {
      return (parts[0][0] + parts[1][0]).toUpperCase();
    }
    return name.substring(0, 2).toUpperCase();
  }
}
