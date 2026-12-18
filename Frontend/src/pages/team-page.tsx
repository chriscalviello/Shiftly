import { useCallback, useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import { Pencil, Plus, Search, Trash2, Users } from "lucide-react";

import { organizationService } from "@/services/organization-service";
import { departmentService } from "@/services/department-service";
import { employeeService } from "@/services/employee-service";

import type { Organization } from "@/types/organization";
import type { Department } from "@/types/department";
import type { Employee } from "@/types/employee";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";

import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";

import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";

import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";

interface TeamMember extends Employee {
  departmentIdentifier: string;
  departmentName: string;
}

interface EmployeeFormData {
  firstName: string;
  lastName: string;
  departmentIdentifier: string;
}

const selectClassName =
  "h-10 w-full rounded-md border border-input bg-background px-3 py-2 text-sm outline-none focus-visible:ring-2 focus-visible:ring-ring";

export function TeamPage() {
  const [departments, setDepartments] = useState<Department[]>([]);
  const [employees, setEmployees] = useState<TeamMember[]>([]);

  const [selectedDepartmentId, setSelectedDepartmentId] = useState("all");
  const [searchTerm, setSearchTerm] = useState("");

  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);

  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const [isDialogOpen, setIsDialogOpen] = useState(false);
  const [editingEmployee, setEditingEmployee] = useState<TeamMember | null>(
    null,
  );

  const [employeeToDelete, setEmployeeToDelete] = useState<TeamMember | null>(
    null,
  );

  const [formData, setFormData] = useState<EmployeeFormData>({
    firstName: "",
    lastName: "",
    departmentIdentifier: "",
  });

  const loadTeamData = useCallback(async () => {
    setIsLoading(true);
    setError(null);

    try {
      const pageSize = 100;
      let page = 1;
      let hasNextPage = true;

      const organizations: Organization[] = [];

      while (hasNextPage) {
        const result = await organizationService.getAll(page, pageSize);

        organizations.push(...result.items);
        hasNextPage = result.hasNextPage;
        page++;
      }

      const departmentGroups = await Promise.all(
        organizations.map((organization) =>
          departmentService.getAll(organization.identifier),
        ),
      );

      const allDepartments = departmentGroups.flat();

      setDepartments(allDepartments);

      const employeeGroups = await Promise.all(
        allDepartments.map(async (department) => {
          const departmentEmployees = await employeeService.getAll(
            department.identifier,
          );

          return departmentEmployees.map((employee) => ({
            ...employee,
            departmentIdentifier: department.identifier,
            departmentName: department.name,
          }));
        }),
      );

      setEmployees(employeeGroups.flat());
    } catch {
      setError("Unable to load team members. Please try again.");
    } finally {
      setIsLoading(false);
    }
  }, []);

  const refreshEmployees = useCallback(async () => {
    const employeeGroups = await Promise.all(
      departments.map(async (department) => {
        const departmentEmployees = await employeeService.getAll(
          department.identifier,
        );

        return departmentEmployees.map((employee) => ({
          ...employee,
          departmentIdentifier: department.identifier,
          departmentName: department.name,
        }));
      }),
    );

    setEmployees(employeeGroups.flat());
  }, [departments]);

  useEffect(() => {
    void loadTeamData();
  }, [loadTeamData]);

  const filteredEmployees = useMemo(() => {
    const normalizedSearch = searchTerm.trim().toLocaleLowerCase();

    return employees.filter((employee) => {
      const matchesDepartment =
        selectedDepartmentId === "all" ||
        employee.departmentIdentifier === selectedDepartmentId;
      const fullName = `${employee.firstName} ${employee.lastName}`.toLocaleLowerCase();
      const matchesSearch =
        !normalizedSearch ||
        fullName.includes(normalizedSearch) ||
        employee.departmentName.toLocaleLowerCase().includes(normalizedSearch);

      return matchesDepartment && matchesSearch;
    });
  }, [employees, searchTerm, selectedDepartmentId]);

  function openCreateDialog() {
    setEditingEmployee(null);
    setSuccess(null);
    setError(null);

    setFormData({
      firstName: "",
      lastName: "",
      departmentIdentifier:
        selectedDepartmentId !== "all"
          ? selectedDepartmentId
          : (departments[0]?.identifier ?? ""),
    });

    setIsDialogOpen(true);
  }

  function openEditDialog(employee: TeamMember) {
    setEditingEmployee(employee);
    setSuccess(null);
    setError(null);

    setFormData({
      firstName: employee.firstName,
      lastName: employee.lastName,
      departmentIdentifier: employee.departmentIdentifier,
    });

    setIsDialogOpen(true);
  }

  async function handleSaveEmployee(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (!formData.departmentIdentifier) {
      setError("Please select a department.");
      return;
    }

    setIsSaving(true);
    setError(null);
    setSuccess(null);

    const request = {
      firstName: formData.firstName.trim(),
      lastName: formData.lastName.trim(),
    };

    try {
      if (editingEmployee) {
        await employeeService.update(
          editingEmployee.departmentIdentifier,
          editingEmployee.identifier,
          request,
        );

        setSuccess("Employee updated successfully.");
      } else {
        await employeeService.create(formData.departmentIdentifier, request);

        setSuccess("Employee created successfully.");
      }

      await refreshEmployees();
      setIsDialogOpen(false);
      setEditingEmployee(null);
    } catch {
      setError("Unable to save the employee. Please try again.");
    } finally {
      setIsSaving(false);
    }
  }

  async function handleDeleteEmployee() {
    if (!employeeToDelete) return;

    setIsDeleting(true);
    setError(null);
    setSuccess(null);

    try {
      await employeeService.delete(
        employeeToDelete.departmentIdentifier,
        employeeToDelete.identifier,
      );

      await refreshEmployees();

      setEmployeeToDelete(null);
      setSuccess("Employee deleted successfully.");
    } catch {
      setError("Unable to delete the employee. Please try again.");
    } finally {
      setIsDeleting(false);
    }
  }

  return (
    <div className="flex h-full min-h-0 flex-col gap-6 overflow-hidden p-6 lg:p-8">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Team</h1>
          <p className="mt-1 text-sm text-muted-foreground">
            Manage employees across your departments.
          </p>
        </div>

        <Button
          onClick={openCreateDialog}
          disabled={departments.length === 0 || isLoading}
          className="cursor-pointer"
        >
          <Plus className="mr-2 size-4" />
          Add employee
        </Button>
      </div>

      <div className="flex flex-col gap-4 lg:flex-row lg:items-end lg:justify-between">
        <div className="grid w-full gap-3 sm:grid-cols-2 lg:max-w-2xl">
          <div>
            <label
              htmlFor="department-filter"
              className="mb-2 block text-sm font-medium"
            >
              Department
            </label>

            <select
              id="department-filter"
              value={selectedDepartmentId}
              onChange={(event) => setSelectedDepartmentId(event.target.value)}
              className={selectClassName}
              disabled={departments.length === 0}
            >
              <option value="all">All departments</option>

              {departments.map((department) => (
                <option key={department.identifier} value={department.identifier}>
                  {department.name}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label
              htmlFor="employee-search"
              className="mb-2 block text-sm font-medium"
            >
              Search team
            </label>

            <div className="relative">
              <Search className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
              <Input
                id="employee-search"
                type="search"
                value={searchTerm}
                onChange={(event) => setSearchTerm(event.target.value)}
                placeholder="Name or department"
                aria-label="Search employees by name or department"
                className="pl-9"
                disabled={employees.length === 0}
              />
            </div>
          </div>
        </div>

        <p className="text-sm text-muted-foreground lg:pb-2">
          Showing {filteredEmployees.length} of {employees.length}{" "}
          {employees.length === 1 ? "employee" : "employees"}
        </p>
      </div>

      {success && (
        <div
          role="status"
          className="rounded-md border border-green-200 bg-green-50 px-4 py-3 text-sm text-green-800"
        >
          {success}
        </div>
      )}

      {error && (
        <div
          role="alert"
          className="flex flex-col gap-3 rounded-md border border-destructive/30 bg-destructive/5 px-4 py-3 text-sm text-destructive sm:flex-row sm:items-center sm:justify-between"
        >
          <span>{error}</span>

          <Button
            variant="outline"
            size="sm"
            onClick={() => void loadTeamData()}
            className="cursor-pointer"
          >
            Try again
          </Button>
        </div>
      )}

      <div className="min-h-0 flex-1 overflow-auto rounded-lg border bg-white">
        <Table>
          <TableHeader className="sticky top-0 z-10 bg-muted/40">
            <TableRow className="hover:bg-transparent">
              <TableHead>Employee</TableHead>
              <TableHead>Department</TableHead>
              <TableHead className="w-24 text-right">Actions</TableHead>
            </TableRow>
          </TableHeader>

          <TableBody>
            {isLoading ? (
              <TableRow>
                <TableCell
                  colSpan={3}
                  className="h-32 text-center text-muted-foreground"
                >
                  Loading team members...
                </TableCell>
              </TableRow>
            ) : departments.length === 0 ? (
              <TableRow>
                <TableCell colSpan={3} className="h-40 text-center">
                  <div className="flex flex-col items-center gap-2">
                    <Users className="size-8 text-muted-foreground" />

                    <p className="font-medium">No departments found</p>

                    <p className="text-sm text-muted-foreground">
                      Create a department before adding employees.
                    </p>

                    <Button variant="link" asChild>
                      <Link to="/departments">Go to departments</Link>
                    </Button>
                  </div>
                </TableCell>
              </TableRow>
            ) : filteredEmployees.length === 0 ? (
              <TableRow>
                <TableCell colSpan={3} className="h-40 text-center">
                  <div className="flex flex-col items-center gap-2">
                    <Users className="size-8 text-muted-foreground" />

                    <p className="font-medium">
                      {searchTerm.trim()
                        ? "No matching employees"
                        : "No employees in this department"}
                    </p>

                    <p className="text-sm text-muted-foreground">
                      {searchTerm.trim()
                        ? "Try a different name or department, or clear your search."
                        : "Add an employee to get started."}
                    </p>

                    {searchTerm.trim() ? (
                      <Button
                        variant="link"
                        onClick={() => setSearchTerm("")}
                        className="cursor-pointer"
                      >
                        Clear search
                      </Button>
                    ) : (
                      <Button
                        variant="link"
                        onClick={openCreateDialog}
                        className="cursor-pointer"
                      >
                        Add employee
                      </Button>
                    )}
                  </div>
                </TableCell>
              </TableRow>
            ) : (
              filteredEmployees.map((employee) => (
                <TableRow
                  key={employee.identifier}
                  className="transition-colors hover:bg-muted/30"
                >
                  <TableCell>
                    <div className="font-medium">
                      {employee.firstName} {employee.lastName}
                    </div>
                  </TableCell>

                  <TableCell className="text-muted-foreground">
                    {employee.departmentName}
                  </TableCell>

                  <TableCell>
                    <div className="flex justify-end gap-1">
                      <Button
                        variant="ghost"
                        size="icon"
                        onClick={() => openEditDialog(employee)}
                        aria-label={`Edit ${employee.firstName} ${employee.lastName}`}
                        title="Edit employee"
                        className="cursor-pointer hover:bg-primary/10 hover:text-primary"
                      >
                        <Pencil className="size-4" />
                      </Button>

                      <Button
                        variant="ghost"
                        size="icon"
                        onClick={() => setEmployeeToDelete(employee)}
                        aria-label={`Delete ${employee.firstName} ${employee.lastName}`}
                        title="Delete employee"
                        className="cursor-pointer hover:bg-destructive/10 hover:text-destructive"
                      >
                        <Trash2 className="size-4" />
                      </Button>
                    </div>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </div>

      <Dialog
        open={isDialogOpen}
        onOpenChange={(open) => {
          setIsDialogOpen(open);

          if (!open) {
            setEditingEmployee(null);
          }
        }}
      >
        <DialogContent>
          <form onSubmit={handleSaveEmployee}>
            <DialogHeader>
              <DialogTitle>
                {editingEmployee ? "Edit employee" : "Add employee"}
              </DialogTitle>

              <DialogDescription>
                {editingEmployee
                  ? "Update this employee's details."
                  : "Add a new employee to one of your departments."}
              </DialogDescription>
            </DialogHeader>

            <div className="space-y-4 py-4">
              <div className="space-y-2">
                <label
                  htmlFor="employee-first-name"
                  className="text-sm font-medium"
                >
                  First name
                </label>

                <Input
                  id="employee-first-name"
                  value={formData.firstName}
                  onChange={(event) =>
                    setFormData({
                      ...formData,
                      firstName: event.target.value,
                    })
                  }
                  placeholder="e.g. John"
                  required
                  maxLength={100}
                />
              </div>

              <div className="space-y-2">
                <label
                  htmlFor="employee-last-name"
                  className="text-sm font-medium"
                >
                  Last name
                </label>

                <Input
                  id="employee-last-name"
                  value={formData.lastName}
                  onChange={(event) =>
                    setFormData({
                      ...formData,
                      lastName: event.target.value,
                    })
                  }
                  placeholder="e.g. Smith"
                  required
                  maxLength={100}
                />
              </div>

              <div className="space-y-2">
                <label
                  htmlFor="employee-department"
                  className="text-sm font-medium"
                >
                  Department
                </label>

                <select
                  id="employee-department"
                  value={formData.departmentIdentifier}
                  onChange={(event) =>
                    setFormData({
                      ...formData,
                      departmentIdentifier: event.target.value,
                    })
                  }
                  className={selectClassName}
                  required
                  disabled={Boolean(editingEmployee)}
                >
                  <option value="" disabled>
                    Select a department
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

                {editingEmployee && (
                  <p className="text-xs text-muted-foreground">
                    An employee's department cannot be changed here.
                  </p>
                )}
              </div>
            </div>

            <DialogFooter>
              <Button
                type="button"
                variant="outline"
                onClick={() => setIsDialogOpen(false)}
                disabled={isSaving}
                className="cursor-pointer"
              >
                Cancel
              </Button>

              <Button
                type="submit"
                disabled={isSaving}
                className="cursor-pointer"
              >
                {isSaving
                  ? "Saving..."
                  : editingEmployee
                    ? "Save changes"
                    : "Add employee"}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>

      <AlertDialog
        open={Boolean(employeeToDelete)}
        onOpenChange={(open) => {
          if (!open && !isDeleting) {
            setEmployeeToDelete(null);
          }
        }}
      >
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Delete employee?</AlertDialogTitle>

            <AlertDialogDescription>
              This will permanently delete{" "}
              <strong>
                {employeeToDelete?.firstName} {employeeToDelete?.lastName}
              </strong>
              . This action cannot be undone.
            </AlertDialogDescription>
          </AlertDialogHeader>

          <AlertDialogFooter>
            <AlertDialogCancel disabled={isDeleting} className="cursor-pointer">
              Cancel
            </AlertDialogCancel>

            <Button
              variant="destructive"
              onClick={handleDeleteEmployee}
              disabled={isDeleting}
              className="cursor-pointer"
            >
              {isDeleting ? "Deleting..." : "Delete employee"}
            </Button>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
}
