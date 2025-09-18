export interface DocumentDto {
  id: number;
  fileName: string;
  contentType: string;
  fileSize: number;
  uploadedAt: string;
}

export interface BookingDocumentDto {
  id: number;
  fileName: string;
  documentType: string;
  uploadedBy?: string;
  uploadedAt: string;
  fileSize: number;
  comments?: string;
}


export interface TravelAdminRequestDto {
  id: number;
  projectName: string;
  reason: string;
  bookingType: string;
  flightType: string;
  flightDate?: string;
  checkinDate?: string;
  daysOfStay?: number;
  status: string;
  comments?: string;
  managerComments?: string;
  travelAdminComments?: string;
  createdAt: string;
  assignedToTravelAdminAt?: string;
  employeeName: string;
  employeeEmail: string;
  employeeDepartment: string;
  managerName?: string;
  documents: DocumentDto[];
  bookingDocuments: BookingDocumentDto[];
}
