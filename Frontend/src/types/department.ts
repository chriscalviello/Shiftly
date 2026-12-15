export interface Department {
  identifier: string;
  name: string;
}

export interface CreateDepartmentRequest {
  name: string;
}

export interface UpdateDepartmentRequest {
  name: string;
}

export interface DepartmentShift {
  identifier: string;
  startTime: string;
  endTime: string;
}

export interface CreateDepartmentShiftRequest {
  startTime: string;
  endTime: string;
}

export interface UpdateDepartmentShiftRequest {
  startTime: string;
  endTime: string;
}
