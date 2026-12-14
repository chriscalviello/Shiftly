export interface ScheduleAssignment {
  identifier: string;
  employeeIdentifier: string;
  firstName: string;
  lastName: string;
  date: string;
  isWorking: boolean;
}

export interface Schedule {
  identifier: string;
  departmentIdentifier: string;
  weekStartDate: string;
  assignments: ScheduleAssignment[];
}

export interface SaveScheduleAssignmentRequest {
  employeeIdentifier: string;
  date: string;
  isWorking: boolean;
}

export interface SaveScheduleRequest {
  assignments: SaveScheduleAssignmentRequest[];
}
