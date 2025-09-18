import { Component, ViewChild, ElementRef, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../services/auth.service';
import { TravelRequestService, TravelRequest, CreateTravelRequest } from '../../services/travel-request.service';

@Component({
  selector: 'app-employee-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './employee-dashboard.html',
  styleUrls: ['./employee-dashboard.css']
})
export class EmployeeDashboard implements OnInit {
  today: string = new Date().toISOString().split('T')[0];
  activeSection: string = 'dashboard';
  
  employee = {
    id: 'EMP001',
    name: 'Employee User',
    department: 'Engineering'
  };

  stats = {
    totalRequests: 0,
    pendingRequests: 0,
    approvedRequests: 0,
    rejectedRequests: 0
  };

  newRequest: CreateTravelRequest = {
    projectName: '',
    reason: '',
    bookingType: '',
    flightType: '',
    aadharCard: '',
    flightDate: undefined,
    passportNumber: '',
    checkinDate: undefined,
    daysOfStay: 1,
    mealRequired: undefined,
    mealPreference: ''
  };

  // ADD THIS: String version for ngModel binding
  mealRequiredString: string = '';

  history: TravelRequest[] = [];
  pagedHistory: TravelRequest[] = [];
  currentPage: number = 1;
  itemsPerPage: number = 5;
  totalPages: number = 0;
  Math = Math;
  uploadedFiles: File[] = [];
  showFlightFields = false;
  showHotelFields = false;
  isSubmitting = false;
  errorMessage = '';

  // Details Modal properties
  isDetailsModalOpen: boolean = false;
  selectedRequestDetails: TravelRequest | null = null;

  @ViewChild('fileInput') fileInput!: ElementRef<HTMLInputElement>;

  constructor(
    private authService: AuthService,
    private travelRequestService: TravelRequestService
  ) {}

  ngOnInit(): void {
    this.loadUserInfo();
    this.loadTravelRequests();
  }

  loadUserInfo(): void {
    const userName = this.authService.getUserName(); // Use authService
    const userDepartment = localStorage.getItem('userDepartment');
    const userId = this.authService.getUserId(); // Get user ID

    if (userName) this.employee.name = userName;
    if (userDepartment) this.employee.department = userDepartment;
    if (userId) this.employee.id = userId; // Assign user ID
  }

  // UPDATED METHOD: Convert string to boolean
  onMealRequiredChange(): void {
    console.log('Meal Required String Changed:', this.mealRequiredString);
    
    // Convert string to actual boolean
    if (this.mealRequiredString === 'true') {
      this.newRequest.mealRequired = true;
    } else if (this.mealRequiredString === 'false') {
      this.newRequest.mealRequired = false;
    } else {
      this.newRequest.mealRequired = undefined;
    }

    // Clear meal preference when meal is not required
    if (this.newRequest.mealRequired === false) {
      this.newRequest.mealPreference = '';
    }

    console.log('Converted to boolean:', this.newRequest.mealRequired);
    console.log('Should show meal preference:', this.newRequest.mealRequired === true);
  }

  loadTravelRequests(): void {
    this.travelRequestService.getMyRequests().subscribe({
      next: (requests) => {
        this.history = requests;
        this.totalPages = Math.ceil(this.history.length / this.itemsPerPage);
        this.applyPagination();
        this.updateStats();
      },
      error: (error) => {
        console.error('Error loading travel requests:', error);
      }
    });
  }

  applyPagination(): void {
    const startIndex = (this.currentPage - 1) * this.itemsPerPage;
    const endIndex = startIndex + this.itemsPerPage;
    this.pagedHistory = this.history.slice(startIndex, endIndex);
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

  updateStats(): void {
    this.stats.totalRequests = this.history.length;
    this.stats.pendingRequests = this.history.filter(r => r.status === 'Pending').length;
    this.stats.approvedRequests = this.history.filter(r => r.status === 'Approved').length;
    this.stats.rejectedRequests = this.history.filter(r => r.status === 'Rejected').length;
  }

  setActiveSection(section: string): void {
    this.activeSection = section;
  }

  // UPDATED METHOD: Reset string version too
  onBookingTypeChange(): void {
    this.showFlightFields = ['air', 'both'].includes(this.newRequest.bookingType.toLowerCase());
    this.showHotelFields = ['hotel', 'both'].includes(this.newRequest.bookingType.toLowerCase());
    
    if (!this.showFlightFields) {
      this.newRequest.flightType = '';
      this.newRequest.aadharCard = '';
      this.newRequest.flightDate = undefined;
      this.newRequest.passportNumber = '';
    }
    if (!this.showHotelFields) {
      this.newRequest.checkinDate = undefined;
      this.newRequest.daysOfStay = 1;
      this.newRequest.mealRequired = undefined;
      this.newRequest.mealPreference = '';
      this.mealRequiredString = ''; // RESET STRING VERSION
    }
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

  // UPDATED METHOD: Better debugging
  submitRequest(): void {
    console.log('=== SUBMIT REQUEST DEBUG ===');
    console.log('mealRequiredString:', this.mealRequiredString);
    console.log('mealRequired (boolean):', this.newRequest.mealRequired);
    console.log('typeof mealRequired:', typeof this.newRequest.mealRequired);
    console.log('Full request:', this.newRequest);
    
    if (this.validateForm()) {
      this.isSubmitting = true;
      this.errorMessage = '';

      this.travelRequestService.createRequest(this.newRequest).subscribe({
        next: (response) => {
          console.log('Response:', response);
          
          if (response.success && response.travelRequest) {
            if (this.uploadedFiles.length > 0) {
              this.uploadDocuments(response.travelRequest.id);
            } else {
              alert('Travel request submitted successfully! 🎉');
              this.resetForm();
              this.activeSection = 'history';
              this.loadTravelRequests();
            }
          } else {
            this.errorMessage = response.message;
            let errorMsg = `Failed to submit request: ${response.message}`;
            
            if (response.errors && response.errors.length > 0) {
              errorMsg += '\n\nDetails:\n' + response.errors.join('\n');
            }
            
            alert(errorMsg);
            console.error('Validation errors:', response.errors);
          }
        },
        error: (error) => {
          console.error('HTTP Error:', error);
          this.errorMessage = 'An error occurred while submitting the request';
          alert('Failed to submit travel request. Please check your connection and try again.');
        },
        complete: () => {
          this.isSubmitting = false;
        }
      });
    }
  }

  validateForm(): boolean {
    if (!this.newRequest.projectName || !this.newRequest.reason || !this.newRequest.bookingType) {
      alert('Please fill all required fields: Project Name, Reason, and Booking Type');
      return false;
    }
    
    const bookingType = this.newRequest.bookingType.toLowerCase();
    
    // Validate flight fields
    if (['air', 'both'].includes(bookingType)) {
      if (!this.newRequest.flightType) {
        alert('Please select flight type for air bookings');
        return false;
      }
      if (!this.newRequest.flightDate) {
        alert('Please select flight date for air bookings');
        return false;
      }
      if (this.newRequest.flightType === 'domestic') {
        if (!this.newRequest.aadharCard || !/^[0-9]{12}$/.test(this.newRequest.aadharCard)) {
          alert('Please enter a valid 12-digit Aadhar card number');
          return false;
        }
      }
      if (this.newRequest.flightType === 'international') {
        if (!this.newRequest.aadharCard || !/^[0-9]{12}$/.test(this.newRequest.aadharCard)) {
          alert('Please enter a valid 12-digit Aadhar card number');
          return false;
        }
        if (!this.newRequest.passportNumber || !/^(?=.*[a-zA-Z])(?=.*[0-9])[a-zA-Z0-9]{8}$/.test(this.newRequest.passportNumber)) {
          alert('Please enter a valid 8-character passport number with letters and numbers');
          return false;
        }
      }
    }
    
    // Validate hotel fields
    if (['hotel', 'both'].includes(bookingType)) {
      if (!this.newRequest.checkinDate) {
        alert('Please select check-in date for hotel bookings');
        return false;
      }
      if (!this.newRequest.daysOfStay || this.newRequest.daysOfStay <= 0) {
        alert('Please enter valid days of stay for hotel bookings');
        return false;
      }
      if (this.newRequest.mealRequired === undefined) {
        alert('Please select if meal is required for hotel bookings');
        return false;
      }
      if (this.newRequest.mealRequired === true && !this.newRequest.mealPreference) {
        alert('Please select meal preference when meal is required');
        return false;
      }
    }
    
    return true;
  }

  // UPDATED METHOD: Reset string version too
  resetForm(): void {
    this.newRequest = {
      projectName: '',
      reason: '',
      bookingType: '',
      flightType: '',
      aadharCard: '',
      flightDate: undefined,
      passportNumber: '',
      checkinDate: undefined,
      daysOfStay: 1,
      mealRequired: undefined,
      mealPreference: ''
    };
    this.mealRequiredString = ''; // RESET STRING VERSION
    this.uploadedFiles = [];
    this.showFlightFields = false;
    this.showHotelFields = false;
    this.errorMessage = '';
  }

  getBookingTypeLabel(): string {
    switch (this.newRequest.bookingType.toLowerCase()) {
      case 'air': return 'Air ticket only';
      case 'hotel': return 'Hotel only';
      case 'both': return 'Air Ticket + Hotel Both';
      default: return '';
    }
  }

  getStatusClass(status: string): string {
    switch (status.toLowerCase()) {
      case 'pending': return 'status-pending';
      case 'approved': return 'status-approved';
      case 'rejected': return 'status-rejected';
      default: return 'status-pending';
    }
  }

  editRequest(id: number): void {
    this.travelRequestService.getRequest(id).subscribe({
      next: (request) => {
        if (request) {
          this.newRequest = {
            projectName: request.projectName,
            reason: request.reason,
            bookingType: request.bookingType,
            flightType: request.flightType,
            aadharCard: request.aadharCard,
            flightDate: request.flightDate,
            passportNumber: request.passportNumber,
            checkinDate: request.checkinDate,
            daysOfStay: request.daysOfStay,
            mealRequired: request.mealRequired,
            mealPreference: request.mealPreference
          };
          // Convert boolean mealRequired back to string for ngModel
          this.mealRequiredString = request.mealRequired === true ? 'true' : request.mealRequired === false ? 'false' : '';

          // Set showFlightFields and showHotelFields based on bookingType
          this.showFlightFields = ['air', 'both'].includes(this.newRequest.bookingType.toLowerCase());
          this.showHotelFields = ['hotel', 'both'].includes(this.newRequest.bookingType.toLowerCase());

          this.activeSection = 'dashboard'; // Navigate to the form section
        } else {
          alert('Request not found.');
        }
      },
      error: (error) => {
        console.error('Error fetching request for edit:', error);
        alert('Failed to load request for editing.');
      }
    });
  }

  viewRequest(id: number): void {
    this.travelRequestService.getRequest(id).subscribe({
      next: (request) => {
        if (request) {
          this.selectedRequestDetails = request;
          this.isDetailsModalOpen = true;
        } else {
          alert('Request details not found.');
        }
      },
      error: (error) => {
        console.error('Error fetching request details:', error);
        alert('Failed to load request details.');
      }
    });
  }

  closeDetailsModal(): void {
    this.isDetailsModalOpen = false;
    this.selectedRequestDetails = null;
  }

  cancelRequest(id: number): void {
    if (confirm('Are you sure you want to cancel this travel request?')) {
      this.travelRequestService.cancelRequest(id).subscribe({
        next: (success) => {
          if (success) {
            alert('Travel request cancelled successfully');
            this.loadTravelRequests();
          } else {
            alert('Failed to cancel travel request');
          }
        },
        error: (error) => {
          console.error('Error cancelling request:', error);
          alert('Failed to cancel travel request');
        }
      });
    }
  }

  signOut(): void {
    if (confirm('Are you sure you want to sign out?')) {
      this.authService.logout();
    }
  }

  formatDate(date: Date | string): string {
    if (!date) return '';
    const d = new Date(date);
    return d.toLocaleDateString();
  }

  uploadDocuments(requestId: number): void {
    let uploadCount = 0;
    const totalUploads = this.uploadedFiles.length;

    this.uploadedFiles.forEach((file) => {
      this.travelRequestService.uploadDocument(requestId, file).subscribe({
        next: () => {
          uploadCount++;
          if (uploadCount === totalUploads) {
            alert('Travel request and documents submitted successfully! 🎉');
            this.resetForm();
            this.activeSection = 'history';
            this.loadTravelRequests();
          }
        },
        error: (error) => {
          console.error('Error uploading document:', error);
          alert('Error uploading documents. Please try again.');
        }
      });
    });
  }
}
