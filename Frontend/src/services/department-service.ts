import { apiRequest } from "@/lib/api-client";
import type {
  Department,
  CreateDepartmentRequest,
  UpdateDepartmentRequest,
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
};
