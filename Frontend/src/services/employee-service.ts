import { apiRequest } from "@/lib/api-client";
import type {
  Employee,
  CreateEmployeeRequest,
  UpdateEmployeeRequest,
} from "@/types/employee";

export const employeeService = {
  getAll(departmentIdentifier: string) {
    return apiRequest<Employee[]>(
      `/departments/${departmentIdentifier}/employees`,
    );
  },

  create(departmentIdentifier: string, request: CreateEmployeeRequest) {
    return apiRequest<void>(`/departments/${departmentIdentifier}/employees`, {
      method: "POST",
      body: JSON.stringify(request),
    });
  },

  update(
    departmentIdentifier: string,
    employeeIdentifier: string,
    request: UpdateEmployeeRequest,
  ) {
    return apiRequest<void>(
      `/departments/${departmentIdentifier}/employees/${employeeIdentifier}`,
      {
        method: "PUT",
        body: JSON.stringify(request),
      },
    );
  },

  delete(departmentIdentifier: string, employeeIdentifier: string) {
    return apiRequest<void>(
      `/departments/${departmentIdentifier}/employees/${employeeIdentifier}`,
      {
        method: "DELETE",
      },
    );
  },
};
