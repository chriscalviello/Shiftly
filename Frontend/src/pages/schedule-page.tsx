import { useEffect, useMemo, useRef, useState } from "react";
import { createPortal } from "react-dom";
import { useBlocker } from "react-router-dom";
import { Check, ChevronLeft, ChevronRight, Save, Sparkles } from "lucide-react";

import { Button } from "@/components/ui/button";
import { useAuth } from "@/contexts/auth-context";
import { ApiError } from "@/lib/api-client";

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

interface DepartmentShift {
  identifier: string;
  startTime: string;
  endTime: string;
}

interface SavedScheduleAssignment {
  employeeIdentifier: string;
  firstName?: string;
  lastName?: string;
}

interface SavedScheduleShift {
  identifier?: string;
  date: string;
  departmentShiftIdentifier: string;
  startTime?: string;
  endTime?: string;
  requiredEmployees: number;
  assignments: SavedScheduleAssignment[];
}

interface SavedSchedule {
  shifts: SavedScheduleShift[];
}

interface SaveScheduleShiftRequest {
  departmentShiftIdentifier: string;
  date: string;
  requiredEmployees: number;
  employeeIdentifiers: string[];
}

type PendingAction =
  | { type: "change-week"; offset: number }
  | { type: "change-organization"; identifier: string }
  | { type: "change-department"; identifier: string }
  | null;

const DAY_NAMES = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

const SHIFT_COLORS = [
  {
    cell: "bg-sky-100 text-sky-800 hover:bg-sky-200",
    legend: "bg-sky-400",
  },
  {
    cell: "bg-violet-100 text-violet-800 hover:bg-violet-200",
    legend: "bg-violet-400",
  },
  {
    cell: "bg-emerald-100 text-emerald-800 hover:bg-emerald-200",
    legend: "bg-emerald-400",
  },
  {
    cell: "bg-orange-100 text-orange-800 hover:bg-orange-200",
    legend: "bg-orange-400",
  },
  {
    cell: "bg-pink-100 text-pink-800 hover:bg-pink-200",
    legend: "bg-pink-400",
  },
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

function formatApiDate(date: Date): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");

  return `${year}-${month}-${day}`;
}

function formatTime(value: string): string {
  return value.slice(0, 5);
}

function getShiftDurationHours(shift: DepartmentShift): number {
  const [startHours, startMinutes] = shift.startTime.split(":").map(Number);
  const [endHours, endMinutes] = shift.endTime.split(":").map(Number);

  let minutes = endHours * 60 + endMinutes - (startHours * 60 + startMinutes);
  if (minutes < 0) minutes += 24 * 60;

  return minutes / 60;
}

function createEmptyAssignments(employees: Employee[]) {
  return Object.fromEntries(
    employees.map((employee) => [
      employee.identifier,
      Object.fromEntries(
        Array.from({ length: 7 }, (_, dayIndex) => [dayIndex, null]),
      ),
    ]),
  ) as Record<string, Record<number, string | null>>;
}

function createDefaultRequirements(employees: Employee[]): number[] {
  return Array(7).fill(Math.max(0, employees.length - 2));
}

export function SchedulePage() {
  const { user } = useAuth();
  const isAdmin = user?.isAdmin === true;
  const [organizations, setOrganizations] = useState<Organization[]>([]);
  const [departments, setDepartments] = useState<Department[]>([]);
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [departmentShifts, setDepartmentShifts] = useState<DepartmentShift[]>(
    [],
  );

  const [selectedOrganizationIdentifier, setSelectedOrganizationIdentifier] =
    useState("");
  const [selectedDepartmentIdentifier, setSelectedDepartmentIdentifier] =
    useState("");

  const [assignmentsByEmployee, setAssignmentsByEmployee] = useState<
    Record<string, Record<number, string | null>>
  >({});

  const [requiredEmployeesByDay, setRequiredEmployeesByDay] = useState<
    number[]
  >(Array(7).fill(0));

  const [editingRequirementDay, setEditingRequirementDay] = useState<
    number | null
  >(null);
  const [requirementDraft, setRequirementDraft] = useState("");
  const requirementInputRef = useRef<HTMLInputElement>(null);
  const cancelRequirementEditRef = useRef(false);

  const [weekStart, setWeekStart] = useState(() => getMonday(new Date()));

  const [isLoadingOrganizations, setIsLoadingOrganizations] = useState(true);
  const [isLoadingDepartments, setIsLoadingDepartments] = useState(false);
  const [isLoadingEmployees, setIsLoadingEmployees] = useState(false);
  const [isLoadingShifts, setIsLoadingShifts] = useState(false);
  const [isLoadingSchedule, setIsLoadingSchedule] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [isGenerating, setIsGenerating] = useState(false);

  const [hasLoadedEmployees, setHasLoadedEmployees] = useState(false);
  const [hasLoadedShifts, setHasLoadedShifts] = useState(false);
  const [hasSavedSchedule, setHasSavedSchedule] = useState(false);
  const [hasExistingAssignments, setHasExistingAssignments] = useState(false);
  const [isDirty, setIsDirty] = useState(false);
  const isDirtyRef = useRef(isDirty);

  useEffect(() => {
    isDirtyRef.current = isDirty;
  }, [isDirty]);

  const [pendingAction, setPendingAction] = useState<PendingAction>(null);

  const blocker = useBlocker(isDirty);

  const [openOffCell, setOpenOffCell] = useState<{
    employeeIdentifier: string;
    dayIndex: number;
  } | null>(null);

  const shiftPickerRef = useRef<HTMLDivElement>(null);
  const shiftTriggerRef = useRef<HTMLButtonElement>(null);
  const [shiftPickerPosition, setShiftPickerPosition] = useState<{
    top: number;
    left: number;
  } | null>(null);

  useEffect(() => {
    if (editingRequirementDay === null) return;

    requirementInputRef.current?.focus();
    requirementInputRef.current?.select();
  }, [editingRequirementDay]);

  useEffect(() => {
    if (!openOffCell) return;

    function handleOutsideClick(event: PointerEvent) {
      const target = event.target as Node;
      if (
        !shiftPickerRef.current?.contains(target) &&
        !shiftTriggerRef.current?.contains(target)
      ) {
        setOpenOffCell(null);
      }
    }

    document.addEventListener("pointerdown", handleOutsideClick);

    return () => {
      document.removeEventListener("pointerdown", handleOutsideClick);
    };
  }, [openOffCell]);

  useEffect(() => {
    if (!openOffCell) {
      setShiftPickerPosition(null);
      return;
    }

    function updatePosition() {
      const trigger = shiftTriggerRef.current;
      const picker = shiftPickerRef.current;
      if (!trigger || !picker) return;

      const triggerRect = trigger.getBoundingClientRect();
      const pickerRect = picker.getBoundingClientRect();
      const viewportPadding = 12;
      const gap = 6;
      const spaceBelow = window.innerHeight - triggerRect.bottom - viewportPadding;
      const spaceAbove = triggerRect.top - viewportPadding;
      const placeBelow =
        spaceBelow >= pickerRect.height + gap || spaceBelow >= spaceAbove;

      const top = placeBelow
        ? Math.min(
            triggerRect.bottom + gap,
            window.innerHeight - pickerRect.height - viewportPadding,
          )
        : Math.max(viewportPadding, triggerRect.top - pickerRect.height - gap);
      const left = Math.max(
        viewportPadding,
        Math.min(
          triggerRect.left + triggerRect.width / 2 - pickerRect.width / 2,
          window.innerWidth - pickerRect.width - viewportPadding,
        ),
      );

      setShiftPickerPosition({ top, left });
    }

    updatePosition();
    window.addEventListener("resize", updatePosition);
    window.addEventListener("scroll", updatePosition, true);

    return () => {
      window.removeEventListener("resize", updatePosition);
      window.removeEventListener("scroll", updatePosition, true);
    };
  }, [openOffCell, departmentShifts.length]);

  const [error, setError] = useState<string | null>(null);
  const [saveMessage, setSaveMessage] = useState<string | null>(null);

  useEffect(() => {
    function handleBeforeUnload(event: BeforeUnloadEvent) {
      if (!isDirtyRef.current) return;

      event.preventDefault();
      event.returnValue = "";
    }

    window.addEventListener("beforeunload", handleBeforeUnload);

    return () => {
      window.removeEventListener("beforeunload", handleBeforeUnload);
    };
  }, []);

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
        if (isActive) setError("Unable to load organizations.");
      } finally {
        if (isActive) setIsLoadingOrganizations(false);
      }
    }

    loadOrganizations();

    return () => {
      isActive = false;
    };
  }, []);

  useEffect(() => {
    if (!selectedOrganizationIdentifier) {
      setDepartments([]);
      setSelectedDepartmentIdentifier("");
      setHasLoadedEmployees(false);
      setHasLoadedShifts(false);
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
        if (isActive) setIsLoadingDepartments(false);
      }
    }

    loadDepartments();

    return () => {
      isActive = false;
    };
  }, [selectedOrganizationIdentifier]);

  useEffect(() => {
    if (!selectedDepartmentIdentifier) {
      setEmployees([]);
      setDepartmentShifts([]);
      setAssignmentsByEmployee({});
      setRequiredEmployeesByDay(Array(7).fill(0));
      setHasLoadedEmployees(false);
      setHasLoadedShifts(false);
      setHasSavedSchedule(false);
      setHasExistingAssignments(false);
      setIsDirty(false);
      return;
    }

    let isActive = true;

    async function loadDepartmentData() {
      setHasLoadedEmployees(false);
      setHasLoadedShifts(false);

      try {
        setIsLoadingEmployees(true);
        setIsLoadingShifts(true);
        setError(null);

        const [employeeResult, shiftResult] = await Promise.all([
          employeeService.getAll(selectedDepartmentIdentifier),
          departmentService.getShifts(selectedDepartmentIdentifier),
        ]);

        if (!isActive) return;

        setEmployees(employeeResult);
        setDepartmentShifts(shiftResult);
      } catch {
        if (isActive) {
          setEmployees([]);
          setDepartmentShifts([]);
          setError("Unable to load department employees or shifts.");
        }
      } finally {
        if (isActive) {
          setIsLoadingEmployees(false);
          setIsLoadingShifts(false);
          setHasLoadedEmployees(true);
          setHasLoadedShifts(true);
        }
      }
    }

    loadDepartmentData();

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

  useEffect(() => {
    if (
      !selectedDepartmentIdentifier ||
      !hasLoadedEmployees ||
      !hasLoadedShifts
    ) {
      return;
    }

    let isActive = true;

    async function loadSchedule() {
      try {
        setIsLoadingSchedule(true);
        setError(null);
        setSaveMessage(null);
        setAssignmentsByEmployee({});
        setRequiredEmployeesByDay(createDefaultRequirements(employees));
        setHasSavedSchedule(false);
        setHasExistingAssignments(false);
        setIsDirty(false);

        const result = (await scheduleService.getByWeek(
          selectedDepartmentIdentifier,
          formatApiDate(weekStart),
        )) as SavedSchedule | null;

        if (!isActive) return;

        if (!result) {
          setAssignmentsByEmployee(createEmptyAssignments(employees));
          setRequiredEmployeesByDay(createDefaultRequirements(employees));
          setHasSavedSchedule(false);
          setHasExistingAssignments(false);
          setIsDirty(false);
          return;
        }

        const loadedAssignments: Record<
          string,
          Record<number, string | null>
        > = {};

        employees.forEach((employee) => {
          loadedAssignments[employee.identifier] = {};
          days.forEach((_, dayIndex) => {
            loadedAssignments[employee.identifier][dayIndex] = null;
          });
        });

        const loadedRequirements = createDefaultRequirements(employees);
        const requirementLoadedForDay = Array(7).fill(false) as boolean[];

        result.shifts.forEach((scheduleShift) => {
          const dayIndex = days.findIndex(
            (day) =>
              formatApiDate(day.date) === scheduleShift.date.slice(0, 10),
          );

          if (dayIndex === -1) return;

          if (!requirementLoadedForDay[dayIndex]) {
            loadedRequirements[dayIndex] = scheduleShift.requiredEmployees;
            requirementLoadedForDay[dayIndex] = true;
          }

          scheduleShift.assignments.forEach((assignment) => {
            if (loadedAssignments[assignment.employeeIdentifier]) {
              loadedAssignments[assignment.employeeIdentifier][dayIndex] =
                scheduleShift.departmentShiftIdentifier;
            }
          });
        });

        const savedHasAssignments = result.shifts.some(
          (scheduleShift) => scheduleShift.assignments.length > 0,
        );

        setAssignmentsByEmployee(loadedAssignments);
        setRequiredEmployeesByDay(loadedRequirements);
        setHasSavedSchedule(true);
        setHasExistingAssignments(savedHasAssignments);
        setIsDirty(false);
      } catch (loadError) {
        if (!isActive) return;

        if (loadError instanceof ApiError && loadError.status === 404) {
          setAssignmentsByEmployee(createEmptyAssignments(employees));
          setRequiredEmployeesByDay(createDefaultRequirements(employees));
          setHasSavedSchedule(false);
          setHasExistingAssignments(false);
          setIsDirty(false);
        } else {
          setAssignmentsByEmployee({});
          setRequiredEmployeesByDay(createDefaultRequirements(employees));
          setHasSavedSchedule(false);
          setHasExistingAssignments(false);
          setIsDirty(false);
          setError("Unable to load the schedule.");
        }
      } finally {
        if (isActive) setIsLoadingSchedule(false);
      }
    }

    loadSchedule();

    return () => {
      isActive = false;
    };
  }, [
    selectedDepartmentIdentifier,
    hasLoadedEmployees,
    hasLoadedShifts,
    employees,
    departmentShifts,
    weekStart,
    days,
  ]);

  const shiftColorByIdentifier = useMemo(() => {
    return Object.fromEntries(
      departmentShifts.map((shift, index) => [
        shift.identifier,
        SHIFT_COLORS[index % SHIFT_COLORS.length],
      ]),
    ) as Record<string, (typeof SHIFT_COLORS)[number]>;
  }, [departmentShifts]);

  const staffingCounts = useMemo(() => {
    return days.map(
      (_, dayIndex) =>
        employees.filter(
          (employee) =>
            assignmentsByEmployee[employee.identifier]?.[dayIndex] != null,
        ).length,
    );
  }, [employees, assignmentsByEmployee, days]);

  const hasAssignments = useMemo(
    () =>
      Object.values(assignmentsByEmployee).some((employeeAssignments) =>
        Object.values(employeeAssignments).some(
          (shiftIdentifier) => shiftIdentifier !== null,
        ),
      ),
    [assignmentsByEmployee],
  );

  const currentWeekStart = getMonday(new Date());
  const isCurrentWeek = weekStart.getTime() === currentWeekStart.getTime();
  const todayDate = formatApiDate(new Date());
  const isFutureWeek = weekStart.getTime() > currentWeekStart.getTime();

  const weekRange = `${formatDate(days[0].date)} – ${formatDate(days[6].date)} ${days[6].date.getFullYear()}`;
  const hasMultipleShifts = departmentShifts.length > 1;

  function performChangeWeek(offset: number) {
    setWeekStart((current) => {
      const next = new Date(current);
      next.setDate(next.getDate() + offset * 7);
      return next;
    });

    setSaveMessage(null);
    setOpenOffCell(null);
  }

  function performOrganizationChange(identifier: string) {
    setSelectedOrganizationIdentifier(identifier);
    setSelectedDepartmentIdentifier("");
    setDepartments([]);
    setEmployees([]);
    setDepartmentShifts([]);
    setAssignmentsByEmployee({});
    setRequiredEmployeesByDay(Array(7).fill(0));
    setHasLoadedEmployees(false);
    setHasLoadedShifts(false);
    setHasSavedSchedule(false);
    setHasExistingAssignments(false);
    setIsDirty(false);
    setOpenOffCell(null);
    setEditingRequirementDay(null);
    setError(null);
    setSaveMessage(null);
  }

  function performDepartmentChange(identifier: string) {
    setSelectedDepartmentIdentifier(identifier);
    setEmployees([]);
    setDepartmentShifts([]);
    setAssignmentsByEmployee({});
    setRequiredEmployeesByDay(Array(7).fill(0));
    setHasLoadedEmployees(false);
    setHasLoadedShifts(false);
    setHasSavedSchedule(false);
    setHasExistingAssignments(false);
    setIsDirty(false);
    setOpenOffCell(null);
    setEditingRequirementDay(null);
    setError(null);
    setSaveMessage(null);
  }

  function requestAction(action: Exclude<PendingAction, null>) {
    if (isDirty) {
      setPendingAction(action);
      return;
    }

    executeAction(action);
  }

  function executeAction(action: Exclude<PendingAction, null>) {
    switch (action.type) {
      case "change-week":
        performChangeWeek(action.offset);
        break;

      case "change-organization":
        performOrganizationChange(action.identifier);
        break;

      case "change-department":
        performDepartmentChange(action.identifier);
        break;
    }

    setPendingAction(null);
  }

  function handleStayOnPage() {
    if (pendingAction) {
      setPendingAction(null);
    }

    if (blocker.state === "blocked") {
      blocker.reset();
    }
  }

  function handleDiscardChanges() {
    setIsDirty(false);

    if (pendingAction) {
      executeAction(pendingAction);
      return;
    }

    if (blocker.state === "blocked") {
      blocker.proceed();
    }
  }

  function handleCellClick(employeeIdentifier: string, dayIndex: number) {
    const currentShiftIdentifier =
      assignmentsByEmployee[employeeIdentifier]?.[dayIndex] ?? null;

    if (currentShiftIdentifier) {
      setEmployeeShift(employeeIdentifier, dayIndex, null);
      return;
    }

    if (departmentShifts.length === 0) return;

    if (departmentShifts.length === 1) {
      setEmployeeShift(
        employeeIdentifier,
        dayIndex,
        departmentShifts[0].identifier,
      );
      return;
    }

    setOpenOffCell((current) =>
      current?.employeeIdentifier === employeeIdentifier &&
      current.dayIndex === dayIndex
        ? null
        : { employeeIdentifier, dayIndex },
    );
  }

  function setEmployeeShift(
    employeeIdentifier: string,
    dayIndex: number,
    shiftIdentifier: string | null,
  ) {
    setAssignmentsByEmployee((current) => ({
      ...current,
      [employeeIdentifier]: {
        ...(current[employeeIdentifier] ?? {}),
        [dayIndex]: shiftIdentifier,
      },
    }));

    setIsDirty(true);
    setSaveMessage(null);
    setOpenOffCell(null);
  }

  function setDailyRequirement(dayIndex: number, value: number) {
    const requiredEmployees = Math.max(0, Math.floor(value));

    if (requiredEmployeesByDay[dayIndex] === requiredEmployees) return;

    setRequiredEmployeesByDay((current) =>
      current.map((existingValue, index) =>
        index === dayIndex ? requiredEmployees : existingValue,
      ),
    );

    setIsDirty(true);
    setSaveMessage(null);
  }

  function startEditingRequirement(dayIndex: number) {
    setRequirementDraft(String(requiredEmployeesByDay[dayIndex] ?? 0));
    setEditingRequirementDay(dayIndex);
  }

  function commitRequirementEdit(dayIndex: number) {
    const parsedValue = Number(requirementDraft);

    if (
      requirementDraft.trim() !== "" &&
      Number.isFinite(parsedValue) &&
      parsedValue >= 0
    ) {
      setDailyRequirement(dayIndex, Math.floor(parsedValue));
    }

    setEditingRequirementDay(null);
  }

  function cancelRequirementEdit() {
    cancelRequirementEditRef.current = true;
    requirementInputRef.current?.blur();
    setEditingRequirementDay(null);
  }

  function getWeeklyHours(employeeIdentifier: string): number {
    return days.reduce((total, _, dayIndex) => {
      const shiftIdentifier =
        assignmentsByEmployee[employeeIdentifier]?.[dayIndex] ?? null;
      if (!shiftIdentifier) return total;

      const shift = departmentShifts.find(
        (item) => item.identifier === shiftIdentifier,
      );

      return total + (shift ? getShiftDurationHours(shift) : 0);
    }, 0);
  }

  function getStaffingStatus(actual: number, required: number) {
    if (actual < required) return { className: "text-destructive" };
    if (actual > required) return { className: "text-amber-600" };
    return { className: "text-green-600" };
  }

  function getHoursStatus(hours: number) {
    if (hours < 40) return "text-amber-600";
    if (hours > 40) return "text-blue-600";
    return "text-green-600";
  }

  const isLoading =
    isLoadingOrganizations ||
    isLoadingDepartments ||
    isLoadingEmployees ||
    isLoadingShifts ||
    isLoadingSchedule;

  const isBusy = isLoading || isSaving || isGenerating;

  const canGenerateSchedule =
    !isBusy &&
    !!selectedDepartmentIdentifier &&
    employees.length > 0 &&
    departmentShifts.length > 0 &&
    isFutureWeek &&
    !hasExistingAssignments &&
    !hasAssignments;

  async function handleGenerateSchedule() {
    if (!canGenerateSchedule) return;

    try {
      setIsGenerating(true);
      setError(null);
      setSaveMessage(null);
      setOpenOffCell(null);

      const result = await scheduleService.generate(
        selectedDepartmentIdentifier,
        {
          weekStartDate: formatApiDate(weekStart),
          requiredEmployeesByDay,
        },
      );

      const generatedAssignments = createEmptyAssignments(employees);

      result.shifts.forEach((scheduleShift) => {
        const dayIndex = days.findIndex(
          (day) => formatApiDate(day.date) === scheduleShift.date.slice(0, 10),
        );

        if (dayIndex === -1) return;

        scheduleShift.assignments.forEach((assignment) => {
          if (generatedAssignments[assignment.employeeIdentifier]) {
            generatedAssignments[assignment.employeeIdentifier][dayIndex] =
              scheduleShift.departmentShiftIdentifier;
          }
        });
      });

      setAssignmentsByEmployee(generatedAssignments);
      setIsDirty(true);
      setSaveMessage(null);
    } catch {
      setError(
        "Unable to generate the schedule. Check the staffing requirements and try again.",
      );
    } finally {
      setIsGenerating(false);
    }
  }

  async function handleSaveSchedule() {
    if (!selectedDepartmentIdentifier || employees.length === 0) return;

    const hasInvalidWorkingDays = employees.some((employee) => {
      const assignments = assignmentsByEmployee[employee.identifier] ?? {};
      const workingDays = days.filter(
        (_, dayIndex) => assignments[dayIndex] != null,
      ).length;
      return workingDays !== 5;
    });

    if (hasInvalidWorkingDays) {
      setError("Each employee must have exactly five working days per week.");
      return;
    }

    const shiftsToSave: SaveScheduleShiftRequest[] = [];

    days.forEach((day, dayIndex) => {
      departmentShifts.forEach((departmentShift) => {
        const employeeIdentifiers = employees
          .filter(
            (employee) =>
              assignmentsByEmployee[employee.identifier]?.[dayIndex] ===
              departmentShift.identifier,
          )
          .map((employee) => employee.identifier);

        shiftsToSave.push({
          departmentShiftIdentifier: departmentShift.identifier,
          date: formatApiDate(day.date),
          requiredEmployees: requiredEmployeesByDay[dayIndex] ?? 0,
          employeeIdentifiers,
        });
      });
    });

    try {
      setIsSaving(true);
      setError(null);
      setSaveMessage(null);

      await scheduleService.save(
        selectedDepartmentIdentifier,
        formatApiDate(weekStart),
        { shifts: shiftsToSave },
      );

      setHasSavedSchedule(true);
      setHasExistingAssignments(
        shiftsToSave.some((shift) => shift.employeeIdentifiers.length > 0),
      );
      setIsDirty(false);
      setSaveMessage("Schedule saved successfully.");
    } catch {
      setError("Unable to save the schedule. Please try again.");
    } finally {
      setIsSaving(false);
    }
  }

  const showUnsavedChangesDialog =
    pendingAction !== null || blocker.state === "blocked";

  return (
    <>
      <div className="flex h-full min-h-0 flex-col gap-6 p-6 lg:p-8">
        <div className="space-y-4">
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
            <div>
              <h1 className="text-2xl font-semibold tracking-tight">Schedule</h1>
              <p className="mt-1 text-sm text-muted-foreground">
                Plan and manage your team's weekly schedule.
              </p>
            </div>

            <div className="flex w-full flex-wrap items-center justify-end gap-2 sm:w-auto">
              {!isLoading && employees.length > 0 && (
                <span
                  className={`inline-flex h-8 items-center rounded-full border px-2.5 text-xs font-medium whitespace-nowrap ${
                    isDirty
                      ? "border-amber-200 bg-amber-50 text-amber-700"
                      : hasSavedSchedule
                        ? "border-green-200 bg-green-50 text-green-700"
                        : "border-muted bg-muted/50 text-muted-foreground"
                  }`}
                  role="status"
                  aria-live="polite"
                >
                  {isDirty
                    ? "Unsaved changes"
                    : hasSavedSchedule
                      ? "Saved"
                      : "Draft · Not saved"}
                </span>
              )}

              <Button
                variant="outline"
                className="whitespace-nowrap"
                onClick={handleGenerateSchedule}
                disabled={!canGenerateSchedule}
              >
                <Sparkles className="mr-2 h-4 w-4" />
                {isGenerating ? "Generating..." : "Generate schedule"}
              </Button>

              <Button
                className="whitespace-nowrap"
                onClick={handleSaveSchedule}
                disabled={
                  isBusy ||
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

          <div className="flex flex-wrap items-center justify-between gap-3">
            <div className="flex flex-nowrap items-center gap-3">
              <div className="flex items-center gap-2">
                <Button
                  variant="outline"
                  size="icon"
                  onClick={() =>
                    requestAction({ type: "change-week", offset: -1 })
                  }
                  aria-label="Previous week"
                  disabled={isBusy}
                >
                  <ChevronLeft className="h-4 w-4" />
                </Button>

                <span className="min-w-[180px] text-center text-sm font-medium">
                  {weekRange}
                </span>

                <Button
                  variant="outline"
                  size="icon"
                  onClick={() =>
                    requestAction({ type: "change-week", offset: 1 })
                  }
                  aria-label="Next week"
                  disabled={isBusy}
                >
                  <ChevronRight className="h-4 w-4" />
                </Button>
              </div>
            </div>

            <div className="flex items-center"> 
              {isCurrentWeek ? (
                <span className="inline-flex h-8 items-center gap-1.5 rounded-full border border-emerald-200 bg-emerald-50 px-3 text-xs font-medium text-emerald-700">
                  <span className="h-1.5 w-1.5 rounded-full bg-emerald-500" />
                  Current week
                </span>
              ) : (
                <Button
                  variant="outline"
                  size="sm"
                  className="cursor-pointer whitespace-nowrap"
                  onClick={() =>
                    requestAction({
                      type: "change-week",
                      offset: Math.round(
                        (currentWeekStart.getTime() - weekStart.getTime()) /
                          (7 * 24 * 60 * 60 * 1000),
                      ),
                    })
                  }
                  disabled={isBusy}
                >
                  Go to current week
                </Button>
              )}
            </div>
          </div>
        </div>

        {!isLoading &&
          selectedDepartmentIdentifier &&
          employees.length > 0 &&
          departmentShifts.length > 0 &&
          (!isFutureWeek || hasExistingAssignments || hasAssignments) && (
            <p className="text-xs text-muted-foreground">
              {!isFutureWeek
                ? "Schedule generation is available for future weeks only."
                : "Schedule generation is only available when the schedule has no existing assignments."}
            </p>
          )}

        <div className="flex min-h-0 flex-1 flex-col overflow-hidden rounded-lg border bg-white">
          <div className="flex flex-col gap-4 border-b p-4">
            <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
              <div>
                <h2 className="font-semibold">Weekly roster</h2>

                <p className="mt-1 text-sm text-muted-foreground">
                  Click a scheduled shift to mark the day off. Click Off to
                  choose a shift.
                </p>
              </div>

              <div className="flex flex-wrap items-center gap-4 text-xs text-muted-foreground">
                {hasMultipleShifts &&
                  departmentShifts.map((shift, index) => {
                    const color = SHIFT_COLORS[index % SHIFT_COLORS.length];

                    return (
                      <div
                        key={shift.identifier}
                        className="flex items-center gap-1.5"
                      >
                        <span
                          className={`h-2.5 w-2.5 rounded-sm ${color.legend}`}
                        />
                        <span>
                          {formatTime(shift.startTime)}–
                          {formatTime(shift.endTime)}
                        </span>
                      </div>
                    );
                  })}

                <div className="flex items-center gap-1.5">
                  <span className="h-2.5 w-2.5 rounded-sm bg-muted" />
                  Day off
                </div>
              </div>
            </div>

            <div className="flex flex-col gap-3 sm:flex-row">
              {isAdmin && (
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
                      requestAction({
                        type: "change-organization",
                        identifier: event.target.value,
                      })
                    }
                    disabled={isBusy}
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
              )}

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
                  onChange={(event) =>
                    requestAction({
                      type: "change-department",
                      identifier: event.target.value,
                    })
                  }
                  disabled={
                    !selectedOrganizationIdentifier ||
                    isLoadingDepartments ||
                    departments.length === 0 ||
                    isBusy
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
            <table className="w-full min-w-[1050px] table-fixed border-collapse">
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
                      requiredEmployeesByDay[index] ?? 0,
                    );

                    return (
                      <th
                        key={day.name}
                        className={`sticky top-0 z-20 border-b px-2 py-3 text-center text-sm font-medium ${
                          formatApiDate(day.date) === todayDate
                            ? "bg-primary/[0.04]"
                            : "bg-white"
                        }`}
                      >
                        <div className="flex items-center justify-center gap-1.5">
                          <span>{day.name}</span>
                          {formatApiDate(day.date) === todayDate && (
                            <span className="rounded-full bg-primary/10 px-1.5 py-0.5 text-[10px] font-semibold uppercase tracking-wide text-primary">
                              Today
                            </span>
                          )}
                        </div>

                        <div className="mt-1 text-xs font-normal text-muted-foreground">
                          {formatDate(day.date)}
                        </div>

                        <div
                          className={`mt-1 text-xs font-medium ${status.className}`}
                          aria-label={`Staffing: ${staffingCounts[index]} assigned, ${requiredEmployeesByDay[index] ?? 0} required.`}
                        >
                          {staffingCounts[index]} /{" "}
                          {editingRequirementDay === index ? (
                            <input
                              ref={requirementInputRef}
                              type="number"
                              min={0}
                              step={1}
                              value={requirementDraft}
                              autoFocus
                              aria-label={`Required employees on ${day.name}`}
                              onChange={(event) =>
                                setRequirementDraft(event.target.value)
                              }
                              onBlur={() => {
                                if (cancelRequirementEditRef.current) {
                                  cancelRequirementEditRef.current = false;
                                  return;
                                }

                                commitRequirementEdit(index);
                              }}
                              onKeyDown={(event) => {
                                if (event.key === "Enter") {
                                  event.preventDefault();
                                  event.currentTarget.blur();
                                }

                                if (event.key === "Escape") {
                                  event.preventDefault();
                                  cancelRequirementEdit();
                                }
                              }}
                              className="inline-block h-5 w-8 border-b border-primary bg-transparent p-0 text-center text-xs font-medium focus:outline-none"
                            />
                          ) : (
                            <button
                              type="button"
                              disabled={isBusy}
                              onClick={() => startEditingRequirement(index)}
                              title="Edit required employees"
                              className="cursor-pointer underline decoration-dotted underline-offset-2 hover:text-primary"
                            >
                              {requiredEmployeesByDay[index] ?? 0}
                            </button>
                          )}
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
                    const weeklyHours = getWeeklyHours(employee.identifier);

                    return (
                      <tr
                        key={employee.identifier}
                        className="group border-b transition-colors hover:bg-muted/30"
                      >
                        <td className="sticky left-0 z-10 whitespace-nowrap bg-white px-4 py-2 text-sm font-medium transition-colors group-hover:bg-muted/30">
                          {employee.firstName} {employee.lastName}
                        </td>

                        {days.map((day, dayIndex) => {
                          const shiftIdentifier =
                            assignmentsByEmployee[employee.identifier]?.[
                              dayIndex
                            ] ?? null;
                          const shift = departmentShifts.find(
                            (item) => item.identifier === shiftIdentifier,
                          );
                          const isDayOff = !shiftIdentifier;
                          const isPickerOpen =
                            openOffCell?.employeeIdentifier ===
                              employee.identifier &&
                            openOffCell.dayIndex === dayIndex;

                          const color = shiftIdentifier
                            ? shiftColorByIdentifier[shiftIdentifier]
                            : undefined;

                          return (
                            <td
                              key={day.name}
                              className="relative px-2 py-2 text-center transition-colors group-hover:bg-muted/20"
                            >
                              <Button
                                ref={isPickerOpen ? shiftTriggerRef : null}
                                type="button"
                                variant="ghost"
                                size="sm"
                                disabled={
                                  isBusy || departmentShifts.length === 0
                                }
                                className={`w-full cursor-pointer disabled:cursor-not-allowed ${
                                  hasMultipleShifts
                                    ? "h-10 px-2 py-2 text-xs tracking-tight"
                                    : ""
                                } ${
                                  isDayOff
                                    ? "bg-muted text-muted-foreground hover:bg-muted/70"
                                    : hasMultipleShifts && color
                                      ? color.cell
                                      : "bg-primary/10 text-primary hover:bg-primary/20"
                                }`}
                                onClick={() =>
                                  handleCellClick(employee.identifier, dayIndex)
                                }
                              >
                                {isDayOff
                                  ? "Off"
                                  : hasMultipleShifts && shift
                                    ? `${formatTime(shift.startTime)}–${formatTime(shift.endTime)}`
                                    : "Working"}
                              </Button>

                              {isPickerOpen &&
                                createPortal(
                                  <div
                                    ref={shiftPickerRef}
                                    style={{
                                      position: "fixed",
                                      top: shiftPickerPosition?.top ?? 0,
                                      left: shiftPickerPosition?.left ?? 0,
                                      visibility: shiftPickerPosition
                                        ? "visible"
                                        : "hidden",
                                      zIndex: 100,
                                    }}
                                    className="w-44 rounded-md border bg-white p-2 text-left shadow-lg"
                                  >
                                  <p className="px-2 py-1.5 text-xs font-medium text-muted-foreground">
                                    Select a shift
                                  </p>
                                  <div className="space-y-1">
                                    {departmentShifts.map((option, index) => {
                                      const optionColor =
                                        SHIFT_COLORS[
                                          index % SHIFT_COLORS.length
                                        ];

                                      return (
                                        <button
                                          key={option.identifier}
                                          type="button"
                                          className={`flex w-full cursor-pointer items-center gap-2 rounded px-3 py-2.5 text-left text-xs hover:opacity-80 ${optionColor.cell}`}
                                          onClick={() =>
                                            setEmployeeShift(
                                              employee.identifier,
                                              dayIndex,
                                              option.identifier,
                                            )
                                          }
                                        >
                                          <span className="font-medium">
                                            {formatTime(option.startTime)}–
                                            {formatTime(option.endTime)}
                                          </span>
                                        </button>
                                      );
                                    })}
                                  </div>
                                  </div>,
                                  document.body,
                                )}
                            </td>
                          );
                        })}

                        <td
                          className={`sticky right-0 z-10 bg-white px-4 py-2 text-right text-sm font-medium tabular-nums transition-colors group-hover:bg-muted/30 ${getHoursStatus(
                            weeklyHours,
                          )}`}
                        >
                          {weeklyHours}h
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
            requirement. The requirement applies to the whole day, across all
            shifts. Each employee is scheduled for five working days per week.
          </div>
        </div>
      </div>

      {showUnsavedChangesDialog && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4"
          onMouseDown={(event) => {
            if (event.target === event.currentTarget) {
              handleStayOnPage();
            }
          }}
        >
          <div
            role="alertdialog"
            aria-modal="true"
            aria-labelledby="unsaved-dialog-title"
            aria-describedby="unsaved-dialog-description"
            className="w-full max-w-md rounded-lg border bg-white p-6 shadow-xl"
          >
            <h2
              id="unsaved-dialog-title"
              className="text-lg font-semibold tracking-tight"
            >
              Unsaved changes
            </h2>

            <p
              id="unsaved-dialog-description"
              className="mt-2 text-sm text-muted-foreground"
            >
              You have unsaved changes to this schedule. If you continue, your
              changes will be lost.
            </p>

            <div className="mt-6 flex justify-end gap-3">
              <Button
                type="button"
                variant="outline"
                onClick={handleStayOnPage}
              >
                Stay on this page
              </Button>

              <Button
                type="button"
                variant="destructive"
                onClick={handleDiscardChanges}
              >
                Discard changes
              </Button>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
