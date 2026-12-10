export interface Employee {
  identifier: string;
  firstName: string;
  lastName: string;
}

export interface CreateEmployeeRequest {
  firstName: string;
  lastName: string;
}

export interface UpdateEmployeeRequest {
  firstName: string;
  lastName: string;
}
