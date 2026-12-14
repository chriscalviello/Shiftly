import { apiRequest, ApiError } from "@/lib/api-client";
import type { Schedule, SaveScheduleRequest } from "@/types/schedule";

export const scheduleService = {
  async getByWeek(
    departmentIdentifier: string,
    weekStartDate: string,
  ): Promise<Schedule | null> {
    try {
      return await apiRequest<Schedule>(
        `/departments/${departmentIdentifier}/schedules?weekStartDate=${weekStartDate}`,
      );
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) {
        return null;
      }

      throw error;
    }
  },

  save(
    departmentIdentifier: string,
    weekStartDate: string,
    request: SaveScheduleRequest,
  ) {
    return apiRequest<void>(
      `/departments/${departmentIdentifier}/schedules/${weekStartDate}`,
      {
        method: "PUT",
        body: JSON.stringify(request),
      },
    );
  },
};
