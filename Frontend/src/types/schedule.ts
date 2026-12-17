export interface ScheduleAssignment {
  identifier: string;
  employeeIdentifier: string;
  firstName: string;
  lastName: string;
}

export interface ScheduleShift {
  identifier: string;
  date: string;
  departmentShiftIdentifier: string;
  startTime: string;
  endTime: string;
  requiredEmployees: number;
  assignments: ScheduleAssignment[];
}

export interface Schedule {
  identifier: string;
  departmentIdentifier: string;
  weekStartDate: string;
  shifts: ScheduleShift[];
}

export interface SaveScheduleRequest {
  shifts: SaveScheduleShiftRequest[];
}

export interface SaveScheduleShiftRequest {
  departmentShiftIdentifier: string;
  date: string;
  requiredEmployees: number;
  employeeIdentifiers: string[];
}

export interface GenerateScheduleRequest {
  weekStartDate: string;
  requiredEmployeesByDay: number[];
}
