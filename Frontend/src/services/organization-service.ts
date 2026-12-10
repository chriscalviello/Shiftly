import { apiRequest } from "@/lib/api-client";
import type {
  Organization,
  CreateOrganizationRequest,
  UpdateOrganizationRequest,
  PagedResult,
} from "@/types/organization";

export const organizationService = {
  getAll(page = 1, pageSize = 20) {
    return apiRequest<PagedResult<Organization>>(
      `/organizations?page=${page}&pageSize=${pageSize}`,
    );
  },

  getByIdentifier(identifier: string) {
    return apiRequest<Organization>(`/organizations/${identifier}`);
  },

  create(request: CreateOrganizationRequest) {
    return apiRequest<void>("/organizations", {
      method: "POST",
      body: JSON.stringify(request),
    });
  },

  update(identifier: string, request: UpdateOrganizationRequest) {
    return apiRequest<void>(`/organizations/${identifier}`, {
      method: "PUT",
      body: JSON.stringify(request),
    });
  },

  delete(identifier: string) {
    return apiRequest<void>(`/organizations/${identifier}`, {
      method: "DELETE",
    });
  },
};
