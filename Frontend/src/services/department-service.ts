import { apiRequest } from "@/lib/api-client";
import type {
  Department,
  CreateDepartmentRequest,
  UpdateDepartmentRequest,
  DepartmentShift,
  CreateDepartmentShiftRequest,
  UpdateDepartmentShiftRequest,
} from "@/types/department";

export const departmentService = {
  getAll(organizationIdentifier: string) {
    return apiRequest<Department[]>(
      `/organizations/${organizationIdentifier}/departments`,
    );
  },

  create(organizationIdentifier: string, request: CreateDepartmentRequest) {
    return apiRequest<void>(
      `/organizations/${organizationIdentifier}/departments`,
      {
        method: "POST",
        body: JSON.stringify(request),
      },
    );
  },

  update(
    organizationIdentifier: string,
    departmentIdentifier: string,
    request: UpdateDepartmentRequest,
  ) {
    return apiRequest<void>(
      `/organizations/${organizationIdentifier}/departments/${departmentIdentifier}`,
      {
        method: "PUT",
        body: JSON.stringify(request),
      },
    );
  },

  delete(organizationIdentifier: string, departmentIdentifier: string) {
    return apiRequest<void>(
      `/organizations/${organizationIdentifier}/departments/${departmentIdentifier}`,
      {
        method: "DELETE",
      },
    );
  },

  getShifts(departmentIdentifier: string) {
    return apiRequest<DepartmentShift[]>(
      `/departments/${departmentIdentifier}/shifts`,
    );
  },

  createShift(
    departmentIdentifier: string,
    request: CreateDepartmentShiftRequest,
  ) {
    return apiRequest<DepartmentShift>(
      `/departments/${departmentIdentifier}/shifts`,
      {
        method: "POST",
        body: JSON.stringify(request),
      },
    );
  },

  updateShift(
    departmentIdentifier: string,
    shiftIdentifier: string,
    request: UpdateDepartmentShiftRequest,
  ) {
    return apiRequest<void>(
      `/departments/${departmentIdentifier}/shifts/${shiftIdentifier}`,
      {
        method: "PUT",
        body: JSON.stringify(request),
      },
    );
  },

  deleteShift(departmentIdentifier: string, shiftIdentifier: string) {
    return apiRequest<void>(
      `/departments/${departmentIdentifier}/shifts/${shiftIdentifier}`,
      {
        method: "DELETE",
      },
    );
  },
};
