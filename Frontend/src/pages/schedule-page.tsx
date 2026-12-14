import { useEffect, useMemo, useState } from "react";
import { Check, ChevronLeft, ChevronRight, Save } from "lucide-react";

import { Button } from "@/components/ui/button";

import { organizationService } from "@/services/organization-service";
import { departmentService } from "@/services/department-service";
import { employeeService } from "@/services/employee-service";
import { scheduleService } from "@/services/schedule-service";

import type { Organization } from "@/types/organization";
import type { Department } from "@/types/department";
import type { Employee } from "@/types/employee";

interface ScheduleDay {
  name: string;
  date: Date;
}

const DAY_NAMES = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

const STAFFING_TARGETS = [10, 10, 11, 11, 11, 11, 11];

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

function formatApiDate(date: Date): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");

  return `${year}-${month}-${day}`;
}

function createDefaultAssignments(employees: Employee[]) {
  const assignments: Record<string, number[]> = {};

  employees.forEach((employee, index) => {
    const firstDayOff = index % 7;
    const secondDayOff = (index + 1) % 7;

    assignments[employee.identifier] = [firstDayOff, secondDayOff].sort();
  });

  return assignments;
}

export function SchedulePage() {
  const [organizations, setOrganizations] = useState<Organization[]>([]);
  const [departments, setDepartments] = useState<Department[]>([]);
  const [employees, setEmployees] = useState<Employee[]>([]);

  const [selectedOrganizationIdentifier, setSelectedOrganizationIdentifier] =
    useState("");
  const [selectedDepartmentIdentifier, setSelectedDepartmentIdentifier] =
    useState("");

  const [daysOffByEmployee, setDaysOffByEmployee] = useState<
    Record<string, number[]>
  >({});

  const [weekStart, setWeekStart] = useState(() => getMonday(new Date()));

  const [isLoadingOrganizations, setIsLoadingOrganizations] = useState(true);
  const [isLoadingDepartments, setIsLoadingDepartments] = useState(false);
  const [isLoadingEmployees, setIsLoadingEmployees] = useState(false);
  const [isLoadingSchedule, setIsLoadingSchedule] = useState(false);
  const [isSaving, setIsSaving] = useState(false);

  const [hasLoadedEmployees, setHasLoadedEmployees] = useState(false);
  const [hasSavedSchedule, setHasSavedSchedule] = useState(false);
  const [isDirty, setIsDirty] = useState(false);

  const [error, setError] = useState<string | null>(null);
  const [saveMessage, setSaveMessage] = useState<string | null>(null);

  // Load organizations.
  useEffect(() => {
    let isActive = true;

    async function loadOrganizations() {
      try {
        setIsLoadingOrganizations(true);
        setError(null);

        const result = await organizationService.getAll(1, 100);

        if (!isActive) return;

        setOrganizations(result.items);

        if (result.items.length > 0) {
          setSelectedOrganizationIdentifier(result.items[0].identifier);
        }
      } catch {
        if (isActive) {
          setError("Unable to load organizations.");
        }
      } finally {
        if (isActive) {
          setIsLoadingOrganizations(false);
        }
      }
    }

    loadOrganizations();

    return () => {
      isActive = false;
    };
  }, []);

  // Load departments whenever the selected organization changes.
  useEffect(() => {
    if (!selectedOrganizationIdentifier) {
      setDepartments([]);
      setSelectedDepartmentIdentifier("");
      setHasLoadedEmployees(false);
      return;
    }

    let isActive = true;

    async function loadDepartments() {
      try {
        setIsLoadingDepartments(true);
        setError(null);

        const result = await departmentService.getAll(
          selectedOrganizationIdentifier,
        );

        if (!isActive) return;

        setDepartments(result);
        setSelectedDepartmentIdentifier(result[0]?.identifier ?? "");
      } catch {
        if (isActive) {
          setDepartments([]);
          setSelectedDepartmentIdentifier("");
          setError("Unable to load departments.");
        }
      } finally {
        if (isActive) {
          setIsLoadingDepartments(false);
        }
      }
    }

    loadDepartments();

    return () => {
      isActive = false;
    };
  }, [selectedOrganizationIdentifier]);

  // Load employees whenever the selected department changes.
  useEffect(() => {
    if (!selectedDepartmentIdentifier) {
      setEmployees([]);
      setDaysOffByEmployee({});
      setHasLoadedEmployees(false);
      setHasSavedSchedule(false);
      setIsDirty(false);
      return;
    }

    let isActive = true;

    async function loadEmployees() {
      try {
        setIsLoadingEmployees(true);
        setHasLoadedEmployees(false);
        setError(null);

        const result = await employeeService.getAll(
          selectedDepartmentIdentifier,
        );

        if (!isActive) return;

        setEmployees(result);
      } catch {
        if (isActive) {
          setEmployees([]);
          setDaysOffByEmployee({});
          setError("Unable to load employees.");
        }
      } finally {
        if (isActive) {
          setIsLoadingEmployees(false);
          setHasLoadedEmployees(true);
        }
      }
    }

    loadEmployees();

    return () => {
      isActive = false;
    };
  }, [selectedDepartmentIdentifier]);

  const days = useMemo<ScheduleDay[]>(() => {
    return DAY_NAMES.map((name, index) => {
      const date = new Date(weekStart);
      date.setDate(weekStart.getDate() + index);

      return { name, date };
    });
  }, [weekStart]);

  // Load the saved schedule after employees have been loaded.
  useEffect(() => {
    if (!selectedDepartmentIdentifier || !hasLoadedEmployees) {
      return;
    }

    let isActive = true;

    async function loadSchedule() {
      try {
        setIsLoadingSchedule(true);
        setError(null);
        setSaveMessage(null);

        const result = await scheduleService.getByWeek(
          selectedDepartmentIdentifier,
          formatApiDate(weekStart),
        );

        if (!isActive) return;

        if (!result) {
          // No saved schedule: initialize the default roster.
          setDaysOffByEmployee(createDefaultAssignments(employees));
          setHasSavedSchedule(false);
          setIsDirty(false);
          return;
        }

        // Convert saved daily assignments into the UI's days-off structure.
        const loadedAssignments: Record<string, number[]> = {};

        employees.forEach((employee) => {
          loadedAssignments[employee.identifier] = [];
        });

        result.assignments.forEach((assignment) => {
          const dayIndex = days.findIndex(
            (day) => formatApiDate(day.date) === assignment.date.slice(0, 10),
          );

          if (dayIndex === -1) return;

          if (!assignment.isWorking) {
            loadedAssignments[assignment.employeeIdentifier]?.push(dayIndex);
          }
        });

        setDaysOffByEmployee(loadedAssignments);
        setHasSavedSchedule(true);
        setIsDirty(false);
      } catch {
        if (isActive) {
          setError("Unable to load the schedule.");
        }
      } finally {
        if (isActive) {
          setIsLoadingSchedule(false);
        }
      }
    }

    loadSchedule();

    return () => {
      isActive = false;
    };
  }, [
    selectedDepartmentIdentifier,
    hasLoadedEmployees,
    employees,
    weekStart,
    days,
  ]);

  const staffingCounts = useMemo(() => {
    return days.map(
      (_, dayIndex) =>
        employees.filter((employee) => {
          const daysOff = daysOffByEmployee[employee.identifier] ?? [];
          return !daysOff.includes(dayIndex);
        }).length,
    );
  }, [employees, daysOffByEmployee, days]);

  const weekRange = `${formatDate(days[0].date)} – ${formatDate(days[6].date)} ${days[6].date.getFullYear()}`;

  function changeWeek(offset: number) {
    setWeekStart((current) => {
      const next = new Date(current);
      next.setDate(next.getDate() + offset * 7);
      return next;
    });

    setSaveMessage(null);
  }

  function handleOrganizationChange(identifier: string) {
    setSelectedOrganizationIdentifier(identifier);
    setSelectedDepartmentIdentifier("");
    setDepartments([]);
    setEmployees([]);
    setDaysOffByEmployee({});
    setHasLoadedEmployees(false);
    setHasSavedSchedule(false);
    setIsDirty(false);
    setError(null);
    setSaveMessage(null);
  }

  function handleDepartmentChange(identifier: string) {
    setSelectedDepartmentIdentifier(identifier);
    setEmployees([]);
    setDaysOffByEmployee({});
    setHasLoadedEmployees(false);
    setHasSavedSchedule(false);
    setIsDirty(false);
    setError(null);
    setSaveMessage(null);
  }

  function toggleWorkingDay(employeeIdentifier: string, dayIndex: number) {
    setDaysOffByEmployee((current) => {
      const currentDaysOff = current[employeeIdentifier] ?? [5, 6];
      const isDayOff = currentDaysOff.includes(dayIndex);

      return {
        ...current,
        [employeeIdentifier]: isDayOff
          ? currentDaysOff.filter((day) => day !== dayIndex)
          : [...currentDaysOff, dayIndex].sort(),
      };
    });

    setIsDirty(true);
    setSaveMessage(null);
  }

  function getWeeklyHours(employeeIdentifier: string): number {
    const daysOff = daysOffByEmployee[employeeIdentifier] ?? [5, 6];
    return (7 - daysOff.length) * 8;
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

  async function handleSaveSchedule() {
    if (!selectedDepartmentIdentifier || employees.length === 0) {
      return;
    }

    // The current MVP requires five working days per employee.
    const hasInvalidWorkingDays = employees.some((employee) => {
      const daysOff = daysOffByEmployee[employee.identifier] ?? [5, 6];
      return daysOff.length !== 2;
    });

    if (hasInvalidWorkingDays) {
      setError("Each employee must have exactly five working days per week.");
      return;
    }

    const assignments = employees.flatMap((employee) => {
      const daysOff = daysOffByEmployee[employee.identifier] ?? [5, 6];

      return days.map((day, dayIndex) => ({
        employeeIdentifier: employee.identifier,
        date: formatApiDate(day.date),
        isWorking: !daysOff.includes(dayIndex),
      }));
    });

    try {
      setIsSaving(true);
      setError(null);
      setSaveMessage(null);

      await scheduleService.save(
        selectedDepartmentIdentifier,
        formatApiDate(weekStart),
        { assignments },
      );

      setHasSavedSchedule(true);
      setIsDirty(false);
      setSaveMessage("Schedule saved successfully.");
    } catch {
      setError("Unable to save the schedule. Please try again.");
    } finally {
      setIsSaving(false);
    }
  }

  const isLoading =
    isLoadingOrganizations ||
    isLoadingDepartments ||
    isLoadingEmployees ||
    isLoadingSchedule;

  return (
    <div className="flex h-full min-h-0 flex-col gap-6 p-6 lg:p-8">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Schedule</h1>
          <p className="mt-1 text-sm text-muted-foreground">
            Plan and manage your team's weekly schedule.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          <div className="flex items-center gap-2">
            <Button
              variant="outline"
              size="icon"
              onClick={() => changeWeek(-1)}
              aria-label="Previous week"
              disabled={isSaving}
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
              disabled={isSaving}
            >
              <ChevronRight className="h-4 w-4" />
            </Button>
          </div>

          <Button
            onClick={handleSaveSchedule}
            disabled={
              isLoading ||
              isSaving ||
              !selectedDepartmentIdentifier ||
              employees.length === 0 ||
              !isDirty
            }
          >
            {isSaving ? (
              "Saving..."
            ) : (
              <>
                <Save className="mr-2 h-4 w-4" />
                Save schedule
              </>
            )}
          </Button>
        </div>
      </div>

      <div className="flex min-h-0 flex-1 flex-col overflow-hidden rounded-lg border bg-white">
        <div className="flex flex-col gap-4 border-b p-4">
          <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
            <div>
              <div className="flex flex-wrap items-center gap-2">
                <h2 className="font-semibold">Weekly roster</h2>

                {!isLoading && employees.length > 0 && (
                  <span
                    className={`inline-flex items-center rounded-full border px-2 py-0.5 text-xs font-medium ${
                      isDirty
                        ? "border-amber-200 bg-amber-50 text-amber-700"
                        : hasSavedSchedule
                          ? "border-green-200 bg-green-50 text-green-700"
                          : "border-amber-200 bg-amber-50 text-amber-700"
                    }`}
                  >
                    {isDirty
                      ? "Unsaved changes"
                      : hasSavedSchedule
                        ? "Saved"
                        : "Draft · Not saved"}
                  </span>
                )}
              </div>

              <p className="mt-1 text-sm text-muted-foreground">
                {hasSavedSchedule
                  ? "Click a day to switch between working and day off."
                  : "We've generated a suggested roster. Review and adjust it before saving."}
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

          <div className="flex flex-col gap-3 sm:flex-row">
            <div className="flex flex-1 flex-col gap-1.5">
              <label
                htmlFor="schedule-organization"
                className="text-xs font-medium text-muted-foreground"
              >
                Organization
              </label>

              <select
                id="schedule-organization"
                value={selectedOrganizationIdentifier}
                onChange={(event) =>
                  handleOrganizationChange(event.target.value)
                }
                disabled={isLoadingOrganizations || isSaving}
                className="h-9 w-full rounded-md border border-input bg-white px-3 text-sm"
              >
                <option value="">
                  {isLoadingOrganizations
                    ? "Loading organizations..."
                    : "Select organization"}
                </option>

                {organizations.map((organization) => (
                  <option
                    key={organization.identifier}
                    value={organization.identifier}
                  >
                    {organization.name}
                  </option>
                ))}
              </select>
            </div>

            <div className="flex flex-1 flex-col gap-1.5">
              <label
                htmlFor="schedule-department"
                className="text-xs font-medium text-muted-foreground"
              >
                Department
              </label>

              <select
                id="schedule-department"
                value={selectedDepartmentIdentifier}
                onChange={(event) => handleDepartmentChange(event.target.value)}
                disabled={
                  !selectedOrganizationIdentifier ||
                  isLoadingDepartments ||
                  departments.length === 0 ||
                  isSaving
                }
                className="h-9 w-full rounded-md border border-input bg-white px-3 text-sm disabled:cursor-not-allowed disabled:opacity-50"
              >
                <option value="">
                  {isLoadingDepartments
                    ? "Loading departments..."
                    : "Select department"}
                </option>

                {departments.map((department) => (
                  <option
                    key={department.identifier}
                    value={department.identifier}
                  >
                    {department.name}
                  </option>
                ))}
              </select>
            </div>
          </div>

          {saveMessage && (
            <p className="flex items-center gap-1.5 text-xs font-medium text-green-600">
              <Check className="h-3.5 w-3.5" />
              {saveMessage}
            </p>
          )}
        </div>

        {error && (
          <div className="border-b bg-destructive/5 px-4 py-3 text-sm text-destructive">
            {error}
          </div>
        )}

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
                <th className="sticky left-0 top-0 z-30 border-b bg-white px-4 py-3 text-left text-sm font-medium">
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

                <th className="sticky right-0 top-0 z-30 border-b bg-white px-4 py-3 text-right text-sm font-medium">
                  Hours
                </th>
              </tr>
            </thead>

            <tbody>
              {isLoading ? (
                <tr>
                  <td
                    colSpan={9}
                    className="px-4 py-12 text-center text-sm text-muted-foreground"
                  >
                    Loading schedule...
                  </td>
                </tr>
              ) : employees.length === 0 ? (
                <tr>
                  <td
                    colSpan={9}
                    className="px-4 py-12 text-center text-sm text-muted-foreground"
                  >
                    {!selectedOrganizationIdentifier
                      ? "Create an organization to get started."
                      : !selectedDepartmentIdentifier
                        ? "Select a department to view its employees."
                        : "No employees found in this department."}
                  </td>
                </tr>
              ) : (
                employees.map((employee) => {
                  const daysOff = daysOffByEmployee[employee.identifier] ?? [
                    5, 6,
                  ];

                  return (
                    <tr key={employee.identifier} className="border-b">
                      <td className="sticky left-0 z-10 bg-white px-4 py-2 text-sm font-medium">
                        {employee.firstName} {employee.lastName}
                      </td>

                      {days.map((day, dayIndex) => {
                        const isDayOff = daysOff.includes(dayIndex);

                        return (
                          <td key={day.name} className="px-2 py-2 text-center">
                            <Button
                              type="button"
                              variant="ghost"
                              size="sm"
                              disabled={isSaving}
                              className={
                                isDayOff
                                  ? "w-full bg-muted text-muted-foreground hover:bg-muted/70"
                                  : "w-full bg-primary/10 text-primary hover:bg-primary/20"
                              }
                              onClick={() =>
                                toggleWorkingDay(employee.identifier, dayIndex)
                              }
                            >
                              {isDayOff ? "Off" : "Working"}
                            </Button>
                          </td>
                        );
                      })}

                      <td className="sticky right-0 z-10 bg-white px-4 py-2 text-right text-sm font-medium tabular-nums">
                        {getWeeklyHours(employee.identifier)}h
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>

        <div className="border-t px-4 py-3 text-xs text-muted-foreground">
          Staffing figures show scheduled employees compared with the daily
          target. Each employee is scheduled for five working days per week.
        </div>
      </div>
    </div>
  );
}
