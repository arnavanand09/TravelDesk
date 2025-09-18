import { Component, ViewChild, ElementRef, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { AuthService } from '../../services/auth.service';
import { UserService } from '../../services/user.service'; // New service
import { Observable } from 'rxjs';
import { HttpClient } from '@angular/common/http';
import { UserDto } from '../../services/user.service';

interface User {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  department: string;
  role: 'Employee' | 'Manager' | 'Travel Admin' | 'Admin';
  manager: string;
  status: 'Active' | 'Inactive';
  password?: string; // Only for new user creation
}

interface CreateUserRequest {
  firstName: string;
  lastName: string;
  email: string;
  password: string;
  department: string;
  role: string;
  ManagerName?: string;
  IsActive: boolean;
}

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  templateUrl: './admin-dashboard.html', 
  styleUrls: ['./admin-dashboard.css'] 
})

export class AdminDashboard implements OnInit { 

  activeSection: string = 'dashboard';

  Math = Math; 
  
  stats = {
    totalUsers: 0,
    activeUsers: 0,
    pendingRequests: 2,
    departments: 6
  };

  users: User[] = [];
  filteredUsers: User[] = [];
  searchTerm: string = '';
  selectedRole: string = 'All Roles';
  
  roles = ['All Roles', 'Employee', 'Manager', 'Travel Admin', 'Admin'];
  currentPage: number = 1;
  itemsPerPage: number = 5;
  totalPages: number = 0;
  paginatedUsers: User[] = [];
  filteredManagers$!: Observable<UserDto[]>; // Changed from managers$

  // Add/Edit User Modal
  isModalOpen: boolean = false;
  modalMode: 'add' | 'edit' = 'add';
  currentUser: User = this.getEmptyUser();
  generatedPassword: string = '';
  isSubmitting: boolean = false;

  constructor(
    private fb: FormBuilder,
    private authService: AuthService,
    private userService: UserService,
    private http: HttpClient
  ) {}

  ngOnInit(): void {
    this.loadUsers();
    this.filterUsers(); // Initialize filtered users
    this.filteredManagers$ = this.userService.getManagers(); // Initialize with all managers
  }

  onRoleChange(): void {
    this.filterUsers(); 
  }

  onDepartmentChange(): void {
    if (this.currentUser.department && this.currentUser.department !== 'All Departments') {
      this.filteredManagers$ = this.userService.getManagersByDepartment(this.currentUser.department);
    } else {
      this.filteredManagers$ = this.userService.getManagers(); // Load all managers if no department selected
    }
    // Clear manager if the previously selected manager is no longer in the filtered list
    this.filteredManagers$.subscribe(managers => {
      const managerExists = managers.some(m => `${m.firstName} ${m.lastName}` === this.currentUser.manager);
      if (!managerExists) {
        this.currentUser.manager = '';
      }
    });
  }

  // Navigation method
  setActiveSection(section: string): void {
    this.activeSection = section;
  }

  // User display methods
  getUserName(): string {
    return localStorage.getItem('userName') || 'Admin User';
  }

  getUserInitials(): string {
    const name = this.getUserName();
    const parts = name.split(' ');
    if (parts.length >= 2) {
      return (parts[0][0] + parts[1][0]).toUpperCase();
    }
    return name.substring(0, 2).toUpperCase();
  }

  getInitials(firstName: string, lastName: string): string {
    if (!firstName || !lastName) return '??';
    return (firstName[0] + lastName[0]).toUpperCase();
  }

  getRoleClass(role: string): string {
    return 'role-' + role.toLowerCase().replace(' ', '-');
  }

loadUsers(): void {
  this.userService.getAllUsers().subscribe({
    next: (usersDto) => {
      this.users = usersDto.map(dto => ({
        ...dto,
        manager: dto.manager ?? '',
        status: (dto as any).status ?? 'Active',
        role: this.mapRole(dto.role)    // Map role string to union type
      }));
      this.filteredUsers = [...this.users];
      this.updateStats();
      this.filterUsers(); // Ensure pagination is applied after loading
      console.log('Users loaded:', this.users);
      console.log('Paginated users:', this.paginatedUsers);
    },
    error: (error) => {
      console.error('Error loading users:', error);
      // Fallback or show error
    }
  });
}
private mapRole(role: string): 'Admin' | 'Manager' | 'Travel Admin' | 'Employee' {
  switch(role.toLowerCase()) {
    case 'admin': return 'Admin';
    case 'manager': return 'Manager';
    case 'travel admin': 
    case 'traveladmin': 
      return 'Travel Admin';
    default: 
      return 'Employee';
  }
}

  // Mock data for development/testing
  private loadMockUsers(): void {
    this.users = [
      { id: 'EMP001', firstName: 'Sarah', lastName: 'Johnson', email: 'sarah.johnson@company.com', department: 'Engineering', role: 'Employee', manager: 'Mike Wilson', status: 'Active' },
      { id: 'EMP002', firstName: 'Michael', lastName: 'Chen', email: 'michael.chen@company.com', department: 'Marketing', role: 'Manager', manager: 'Jennifer Davis', status: 'Active' },
      { id: 'EMP003', firstName: 'Emily', lastName: 'Rodriguez', email: 'emily.rodriguez@company.com', department: 'Sales', role: 'Travel Admin', manager: 'David Kim', status: 'Active' },
      { id: 'EMP004', firstName: 'James', lastName: 'Thompson', email: 'james.thompson@company.com', department: 'HR', role: 'Employee', manager: 'Lisa Brown', status: 'Inactive' },
      { id: 'EMP005', firstName: 'Amanda', lastName: 'White', email: 'amanda.white@company.com', department: 'Engineering', role: 'Admin', manager: '-', status: 'Active' }
    ];
    this.filteredUsers = [...this.users];
    this.updateStats();
  }

  // Filter and search methods
  filterUsers(): void {
    this.filteredUsers = this.users.filter(user => {
      const matchesSearch = !this.searchTerm || 
        user.firstName.toLowerCase().includes(this.searchTerm.toLowerCase()) ||
        user.lastName.toLowerCase().includes(this.searchTerm.toLowerCase()) ||
        user.email.toLowerCase().includes(this.searchTerm.toLowerCase()) ||
        user.id.toLowerCase().includes(this.searchTerm.toLowerCase());
      
      const matchesRole = this.selectedRole === 'All Roles' || 
        user.role === this.selectedRole;

      return matchesSearch && matchesRole;
    });
    this.currentPage = 1; // Reset to first page on filter/search
    this.totalPages = Math.ceil(this.filteredUsers.length / this.itemsPerPage);
    this.applyPagination();
  }

  onSearchChange(): void {
    this.filterUsers();
  }

  goToPage(page: number): void {
    if (page >= 1 && page <= this.totalPages) {
      this.currentPage = page;
      this.applyPagination();
    }
  }

  applyPagination(): void {
    const startIndex = (this.currentPage - 1) * this.itemsPerPage;
    const endIndex = startIndex + this.itemsPerPage;
    this.paginatedUsers = this.filteredUsers.slice(startIndex, endIndex);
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


  

  // Password generation
  generateSecurePassword(): string {
    const lowercase = 'abcdefghijklmnopqrstuvwxyz';
    const uppercase = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ';
    const numbers = '0123456789';
    const symbols = '!@#$%^&*()_+-=[]{}|;:,.<>?';
    
    const allChars = lowercase + uppercase + numbers + symbols;
    let password = '';
    
    // Ensure at least one character from each category
    password += lowercase[Math.floor(Math.random() * lowercase.length)];
    password += uppercase[Math.floor(Math.random() * uppercase.length)];
    password += numbers[Math.floor(Math.random() * numbers.length)];
    password += symbols[Math.floor(Math.random() * symbols.length)];
    
    // Fill remaining characters
    for (let i = 4; i < 12; i++) {
      password += allChars[Math.floor(Math.random() * allChars.length)];
    }
    
    // Shuffle password
    return password.split('').sort(() => Math.random() - 0.5).join('');
  }

  regeneratePassword(): void {
    this.generatedPassword = this.generateSecurePassword();
    this.currentUser.password = this.generatedPassword;
  }

  copyPasswordToClipboard(): void {
    if (navigator.clipboard) {
      navigator.clipboard.writeText(this.generatedPassword).then(() => {
        alert('Password copied to clipboard! 📋');
      });
    } else {
      // Fallback for older browsers
      const textArea = document.createElement('textarea');
      textArea.value = this.generatedPassword;
      document.body.appendChild(textArea);
      textArea.select();
      document.execCommand('copy');
      document.body.removeChild(textArea);
      alert('Password copied to clipboard! 📋');
    }
  }

  // Modal methods
  openAddUserModal(): void {
    this.modalMode = 'add';
    this.currentUser = this.getEmptyUser();
    this.generatedPassword = this.generateSecurePassword();
    this.currentUser.password = this.generatedPassword;
    this.isModalOpen = true;
  }

  openEditUserModal(user: User): void {
    this.modalMode = 'edit';
    this.currentUser = { ...user }; // Create a copy
    this.isModalOpen = true;
  }

  closeModal(): void {
    this.isModalOpen = false;
    this.currentUser = this.getEmptyUser();
    this.generatedPassword = '';
    this.isSubmitting = false;
  }

  // Save user methods
  saveUser(): void {
    if (!this.validateUser()) {
      alert('Please fill all required fields');
      return;
    }

    if (this.modalMode === 'add') {
      this.createNewUser();
    } else {
      this.updateExistingUser();
    }
  }

  createNewUser(): void {
    this.isSubmitting = true;
    
    const createUserRequest: CreateUserRequest = {
      firstName: this.currentUser.firstName,
      lastName: this.currentUser.lastName,
      email: this.currentUser.email,
      password: this.generatedPassword,
      department: this.currentUser.role === 'Admin' ? 'IT' : this.currentUser.department,
      role: this.currentUser.role,
      ManagerName: this.currentUser.manager || undefined,
      IsActive: this.currentUser.status === 'Active'
    };

    // Debug: Log the request data
    console.log('Creating user with data:', JSON.stringify(createUserRequest, null, 2));
    console.log('Current user data:', this.currentUser);

    // Try backend first, fallback to mock
    this.userService.createUser(createUserRequest).subscribe({
      next: (response) => {
        if (response.success) {
          alert(`User created successfully! 🎉\n\nEmail: ${createUserRequest.email}\nPassword: ${this.generatedPassword}\n\n⚠️ Please share these credentials securely with the user.`);
          this.loadUsers(); // Refresh user list
          this.closeModal();
        } else {
          alert(`Failed to create user: ${response.message}`);
        }
      },
      error: (error) => {
        console.error('Error creating user:', error);
        console.error('Backend error details:', error.error); // Add this line
        // Fallback to mock creation
        this.createMockUser(createUserRequest);
      },
      complete: () => {
        this.isSubmitting = false;
      }
    });
  }

  // Mock user creation for development
  private createMockUser(userRequest: CreateUserRequest): void {
    const newUser: User = {
      id: 'EMP' + String(Date.now()).slice(-3),
      firstName: userRequest.firstName,
      lastName: userRequest.lastName,
      email: userRequest.email,
      department: userRequest.department,
      role: userRequest.role as any,
      manager: userRequest.ManagerName || '',
      status: 'Active'
    };
    
    this.users.unshift(newUser);
    this.filterUsers();
    this.updateStats();
    
    alert(`Mock user created successfully! 🎉\n\nEmail: ${userRequest.email}\nPassword: ${this.generatedPassword}\n\n⚠️ Please share these credentials securely with the user.`);
    this.closeModal();
  }

  updateExistingUser(): void {
    this.isSubmitting = true;
    
    // Try backend first
    this.userService.updateUser(this.currentUser.id, this.currentUser).subscribe({
      next: (success) => {
        if (success) {
          alert('User updated successfully!');
          this.loadUsers();
          this.closeModal();
        } else {
          alert('Failed to update user');
        }
      },
      error: (error) => {
        console.error('Error updating user:', error);
        // Fallback to mock update
        this.updateMockUser();
      },
      complete: () => {
        this.isSubmitting = false;
      }
    });
  }

  // Mock user update for development
  private updateMockUser(): void {
    const index = this.users.findIndex(u => u.id === this.currentUser.id);
    if (index !== -1) {
      this.users[index] = { ...this.currentUser };
      this.filterUsers();
      this.updateStats();
      alert('User updated successfully!');
    }
    this.closeModal();
  }

  deleteUser(userId: string): void {
    if (confirm('Are you sure you want to delete this user? This action cannot be undone.')) {
      this.userService.deleteUser(userId).subscribe({
        next: (success) => {
          if (success) {
            alert('User deleted successfully');
            this.loadUsers();
          } else {
            alert('Failed to delete user');
          }
        },
        error: (error) => {
          console.error('Error deleting user:', error);
          // Fallback to mock deletion
          this.deleteMockUser(userId);
        }
      });
    }
  }

  // Mock user deletion for development
  private deleteMockUser(userId: string): void {
    this.users = this.users.filter(u => u.id !== userId);
    this.filterUsers();
    this.updateStats();
    alert('User deleted successfully');
  }

  // Validation and utility methods
  private validateUser(): boolean {
    const isBasicInfoValid = !!(
      this.currentUser.firstName &&
      this.currentUser.lastName &&
      this.currentUser.email &&
      (this.modalMode === 'edit' || this.generatedPassword)
    );

    if (!isBasicInfoValid) {
      return false;
    }

    // Validate department and manager based on role
    if (this.currentUser.role === 'Admin') {
      // Admin role doesn't require department or manager
      return true;
    } else if (this.currentUser.role === 'Manager' || this.currentUser.role === 'Travel Admin') {
      // Manager and Travel Admin roles require department but not manager
      return !!this.currentUser.department;
    } else {
      // Employee role requires both department and manager
      return !!(this.currentUser.department && this.currentUser.manager);
    }
  }

  public getEmptyUser(): User {
    return {
      id: '',
      firstName: '',
      lastName: '',
      email: '',
      password: '', // Initialize password to an empty string
      department: '',
      role: 'Employee',
      manager: '',
      status: 'Active'
    };
  }

  private updateStats(): void {
    this.stats.totalUsers = this.users.length;
    this.stats.activeUsers = this.users.filter(u => u.status === 'Active').length;
  }

  signOut(): void {
    if (confirm('Are you sure you want to sign out?')) {
      this.authService.logout();
    }
  }
}
