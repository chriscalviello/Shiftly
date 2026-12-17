import { apiRequest } from "@/lib/api-client";
import type {
  GenerateScheduleRequest,
  Schedule,
  SaveScheduleRequest,
} from "@/types/schedule";

export const scheduleService = {
  getByWeek(departmentIdentifier: string, weekStartDate: string) {
    return apiRequest<Schedule | null>(
      `/departments/${departmentIdentifier}/schedules?weekStartDate=${weekStartDate}`,
    );
  },

  generate(departmentIdentifier: string, request: GenerateScheduleRequest) {
    return apiRequest<Schedule>(
      `/departments/${departmentIdentifier}/schedules/generate`,
      {
        method: "POST",
        body: JSON.stringify(request),
      },
    );
  },

  save(
    departmentIdentifier: string,
    weekStartDate: string,
    request: SaveScheduleRequest,
  ) {
    return apiRequest<void>(
      `/departments/${departmentIdentifier}/schedules?weekStartDate=${weekStartDate}`,
      {
        method: "PUT",
        body: JSON.stringify(request),
      },
    );
  },
};
