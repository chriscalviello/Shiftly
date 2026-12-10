import { useMemo, useState } from "react";
import { ChevronLeft, ChevronRight } from "lucide-react";

import { Button } from "@/components/ui/button";

interface ScheduleEmployee {
  id: number;
  firstName: string;
  lastName: string;
  daysOff: number[];
}

interface ScheduleDay {
  name: string;
  date: Date;
}

const DAY_NAMES = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

const STAFFING_TARGETS = [10, 10, 11, 11, 11, 11, 11];

const INITIAL_EMPLOYEES: ScheduleEmployee[] = [
  { id: 1, firstName: "John", lastName: "Smith", daysOff: [5, 6] },
  { id: 2, firstName: "Emma", lastName: "Johnson", daysOff: [0, 1] },
  { id: 3, firstName: "Michael", lastName: "Brown", daysOff: [1, 2] },
  { id: 4, firstName: "Olivia", lastName: "Davis", daysOff: [2, 3] },
  { id: 5, firstName: "James", lastName: "Wilson", daysOff: [3, 4] },
  { id: 6, firstName: "Sophia", lastName: "Miller", daysOff: [4, 5] },
  { id: 7, firstName: "William", lastName: "Taylor", daysOff: [5, 6] },
  { id: 8, firstName: "Isabella", lastName: "Anderson", daysOff: [0, 1] },
  { id: 9, firstName: "Benjamin", lastName: "Thomas", daysOff: [1, 2] },
  { id: 10, firstName: "Mia", lastName: "Jackson", daysOff: [2, 3] },
  { id: 11, firstName: "Lucas", lastName: "White", daysOff: [3, 4] },
  { id: 12, firstName: "Charlotte", lastName: "Harris", daysOff: [4, 5] },
  { id: 13, firstName: "Henry", lastName: "Martin", daysOff: [5, 6] },
  { id: 14, firstName: "Amelia", lastName: "Thompson", daysOff: [0, 1] },
  { id: 15, firstName: "Alexander", lastName: "Garcia", daysOff: [1, 2] },
];

function getMonday(date: Date): Date {
  const result = new Date(date);
  const day = result.getDay();
  const difference = day === 0 ? -6 : 1 - day;

  result.setDate(result.getDate() + difference);
  result.setHours(0, 0, 0, 0);

  return result;
}

function formatDate(date: Date): string {
  return date.toLocaleDateString("en-GB", {
    day: "2-digit",
    month: "short",
  });
}

export function SchedulePage() {
  const [employees, setEmployees] = useState(INITIAL_EMPLOYEES);
  const [weekStart, setWeekStart] = useState(() => getMonday(new Date()));

  const days = useMemo<ScheduleDay[]>(() => {
    return DAY_NAMES.map((name, index) => {
      const date = new Date(weekStart);
      date.setDate(weekStart.getDate() + index);

      return { name, date };
    });
  }, [weekStart]);

  const staffingCounts = useMemo(() => {
    return days.map(
      (_, dayIndex) =>
        employees.filter((employee) => !employee.daysOff.includes(dayIndex))
          .length,
    );
  }, [employees, days]);

  const weekRange = `${formatDate(days[0].date)} – ${formatDate(days[6].date)} ${days[6].date.getFullYear()}`;

  function changeWeek(offset: number) {
    setWeekStart((current) => {
      const next = new Date(current);
      next.setDate(next.getDate() + offset * 7);
      return next;
    });
  }

  function toggleWorkingDay(employeeId: number, dayIndex: number) {
    setEmployees((current) =>
      current.map((employee) => {
        if (employee.id !== employeeId) return employee;

        const isDayOff = employee.daysOff.includes(dayIndex);

        return {
          ...employee,
          daysOff: isDayOff
            ? employee.daysOff.filter((day) => day !== dayIndex)
            : [...employee.daysOff, dayIndex].sort(),
        };
      }),
    );
  }

  function getWeeklyHours(employee: ScheduleEmployee): number {
    return (7 - employee.daysOff.length) * 8;
  }

  function getStaffingStatus(count: number, target: number) {
    if (count < target) {
      return {
        label: `${count} / ${target}`,
        className: "text-amber-600",
      };
    }

    if (count > target) {
      return {
        label: `${count} / ${target}`,
        className: "text-blue-600",
      };
    }

    return {
      label: `${count} / ${target}`,
      className: "text-green-600",
    };
  }

  return (
    <div className="flex h-full min-h-0 flex-col gap-6 p-6 lg:p-8">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Schedule</h1>
          <p className="mt-1 text-sm text-muted-foreground">
            Plan and manage your team's weekly schedule.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <Button
            variant="outline"
            size="icon"
            onClick={() => changeWeek(-1)}
            aria-label="Previous week"
          >
            <ChevronLeft className="h-4 w-4" />
          </Button>

          <span className="min-w-[180px] text-center text-sm font-medium">
            {weekRange}
          </span>

          <Button
            variant="outline"
            size="icon"
            onClick={() => changeWeek(1)}
            aria-label="Next week"
          >
            <ChevronRight className="h-4 w-4" />
          </Button>
        </div>
      </div>

      <div className="flex min-h-0 flex-1 flex-col overflow-hidden rounded-lg border bg-white">
        <div className="flex flex-col gap-3 border-b p-4 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h2 className="font-semibold">Weekly roster</h2>
            <p className="mt-1 text-sm text-muted-foreground">
              Click a day to switch between working and day off.
            </p>
          </div>

          <div className="flex items-center gap-4 text-xs text-muted-foreground">
            <div className="flex items-center gap-1.5">
              <span className="h-2.5 w-2.5 rounded-sm bg-primary" />
              Working
            </div>
            <div className="flex items-center gap-1.5">
              <span className="h-2.5 w-2.5 rounded-sm bg-muted" />
              Day off
            </div>
          </div>
        </div>

        <div className="min-h-0 flex-1 overflow-auto">
          <table className="w-full table-fixed border-collapse">
            <colgroup>
              <col className="w-[20%]" />
              {days.map((day) => (
                <col key={day.name} />
              ))}
              <col className="w-[10%]" />
            </colgroup>
            <thead>
              <tr className="bg-white">
                <th className="sticky left-0 top-0 z-30 w-48 border-b bg-white px-4 py-3 text-left text-sm font-medium">
                  Employee
                </th>

                {days.map((day, index) => {
                  const status = getStaffingStatus(
                    staffingCounts[index],
                    STAFFING_TARGETS[index],
                  );

                  return (
                    <th
                      key={day.name}
                      className="sticky top-0 z-20 border-b bg-white px-2 py-3 text-center text-sm font-medium"
                    >
                      <div>{day.name}</div>
                      <div className="mt-1 text-xs font-normal text-muted-foreground">
                        {formatDate(day.date)}
                      </div>
                      <div
                        className={`mt-1 text-xs font-medium ${status.className}`}
                      >
                        {status.label}
                      </div>
                    </th>
                  );
                })}

                <th className="sticky right-0 top-0 z-30 w-24 border-b bg-white px-4 py-3 text-right text-sm font-medium">
                  Hours
                </th>
              </tr>
            </thead>

            <tbody>
              {employees.map((employee) => (
                <tr key={employee.id} className="border-b">
                  <td className="sticky left-0 z-10 bg-white px-4 py-2 text-sm font-medium">
                    {employee.firstName} {employee.lastName}
                  </td>

                  {days.map((day, dayIndex) => {
                    const isDayOff = employee.daysOff.includes(dayIndex);

                    return (
                      <td key={day.name} className="px-2 py-2 text-center">
                        <Button
                          type="button"
                          variant="ghost"
                          size="sm"
                          className={
                            isDayOff
                              ? "w-full bg-muted text-muted-foreground hover:bg-muted/70"
                              : "w-full bg-primary/10 text-primary hover:bg-primary/20"
                          }
                          onClick={() =>
                            toggleWorkingDay(employee.id, dayIndex)
                          }
                        >
                          {isDayOff ? "Off" : "Working"}
                        </Button>
                      </td>
                    );
                  })}

                  <td className="sticky right-0 z-10 bg-white px-4 py-2 text-right text-sm font-medium tabular-nums">
                    {getWeeklyHours(employee)}h
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="border-t px-4 py-3 text-xs text-muted-foreground">
          Staffing figures show scheduled employees compared with the daily
          target. Click any cell to update the schedule.
        </div>
      </div>
    </div>
  );
}
