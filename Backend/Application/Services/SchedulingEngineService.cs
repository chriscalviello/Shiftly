using Application.Interfaces;
using Domain.Entities;

namespace Application.Services;

public class SchedulingEngineService : ISchedulingEngineService
{
    private const int WorkingDaysPerWeek = 5;
    private const int DaysPerWeek = 7;
    private const int MaxConsecutiveWorkingDays = 5;

    public Schedule Generate(
        Department department,
        DateOnly weekStartDate,
        IReadOnlyList<int> requiredEmployeesByDay,
        IReadOnlyDictionary<Guid, IReadOnlySet<DateOnly>> adjacentWeekWorkingDays)
    {
        ArgumentNullException.ThrowIfNull(department);
        ArgumentNullException.ThrowIfNull(requiredEmployeesByDay);
        ArgumentNullException.ThrowIfNull(adjacentWeekWorkingDays);

        ValidateRequest(weekStartDate, requiredEmployeesByDay);

        var employees = department.Employees
            .OrderBy(employee => employee.Identifier)
            .ToList();

        var shifts = department.Shifts
            .Where(shift => shift.IsActive)
            .OrderBy(shift => shift.StartTime)
            .ThenBy(shift => shift.Identifier)
            .ToList();

        if (employees.Count == 0)
            throw new InvalidOperationException(
                "There are no employees in this department.");

        if (shifts.Count == 0)
            throw new InvalidOperationException(
                "There are no active shifts configured for this department.");

        var dailyTargets = CalculateDailyTargets(
            requiredEmployeesByDay,
            employees.Count);

        // Find valid combinations of two days off for every employee.
        // Each combination must respect the five-consecutive-day limit
        // across the previous, generated and next weeks.
        var validPatterns = employees
            .Select(employee => GetValidPatterns(
                employee.Identifier,
                weekStartDate,
                adjacentWeekWorkingDays))
            .ToList();

        for (var employeeIndex = 0;
             employeeIndex < employees.Count;
             employeeIndex++)
        {
            if (validPatterns[employeeIndex].Count == 0)
            {
                var employee = employees[employeeIndex];

                throw new InvalidOperationException(
                    $"Cannot generate a valid schedule for " +
                    $"{employee.FirstName} {employee.LastName}. " +
                    "Their existing assignments in the adjacent weeks " +
                    "do not allow exactly five working days without " +
                    "exceeding five consecutive working days.");
            }
        }

        var workingDays = AssignWorkingDays(
            validPatterns,
            dailyTargets,
            weekStartDate);

        var schedule = new Schedule(department, weekStartDate);

        var scheduleShifts =
            new Dictionary<(int Day, int ShiftId), ScheduleShift>();

        // Create a shift for every active department shift on every day.
        for (var dayIndex = 0; dayIndex < DaysPerWeek; dayIndex++)
        {
            var date = weekStartDate.AddDays(dayIndex);

            foreach (var departmentShift in shifts)
            {
                var scheduleShift = schedule.AddShift(
                    date,
                    departmentShift,
                    requiredEmployeesByDay[dayIndex]);

                scheduleShifts.Add(
                    (dayIndex, departmentShift.Id),
                    scheduleShift);
            }
        }

        // Distribute employees across shifts, avoiding repeated
        // assignments to the same shift whenever possible.
        var shiftLoads = new int[DaysPerWeek, shifts.Count];
        var employeeShiftCounts = new int[employees.Count, shifts.Count];

        for (var dayIndex = 0; dayIndex < DaysPerWeek; dayIndex++)
        {
            var employeesWorkingToday = Enumerable
                .Range(0, employees.Count)
                .Where(employeeIndex =>
                    workingDays[employeeIndex, dayIndex])
                .OrderBy(employeeIndex =>
                    (employeeIndex - dayIndex + employees.Count)
                    % employees.Count)
                .ToList();

            foreach (var employeeIndex in employeesWorkingToday)
            {
                var employee = employees[employeeIndex];

                var selectedShiftIndex = Enumerable
                    .Range(0, shifts.Count)
                    .OrderBy(shiftIndex =>
                        shiftLoads[dayIndex, shiftIndex])
                    .ThenBy(shiftIndex =>
                        employeeShiftCounts[employeeIndex, shiftIndex])
                    .ThenBy(shiftIndex =>
                        (shiftIndex - (employeeIndex + dayIndex) % shifts.Count
                            + shifts.Count) % shifts.Count)
                    .First();

                var selectedDepartmentShift = shifts[selectedShiftIndex];

                var scheduleShift = scheduleShifts[
                    (dayIndex, selectedDepartmentShift.Id)];

                scheduleShift.AddAssignment(employee);

                shiftLoads[dayIndex, selectedShiftIndex]++;
                employeeShiftCounts[employeeIndex, selectedShiftIndex]++;
            }
        }

        return schedule;
    }

    private static void ValidateRequest(
        DateOnly weekStartDate,
        IReadOnlyList<int> requiredEmployeesByDay)
    {
        if (weekStartDate.DayOfWeek != DayOfWeek.Monday)
            throw new ArgumentException(
                "The week start date must be a Monday.",
                nameof(weekStartDate));

        if (requiredEmployeesByDay.Count != DaysPerWeek)
            throw new ArgumentException(
                "Exactly seven daily staffing requirements must be provided.",
                nameof(requiredEmployeesByDay));

        if (requiredEmployeesByDay.Any(requirement => requirement < 0))
            throw new ArgumentException(
                "Daily staffing requirements cannot be negative.",
                nameof(requiredEmployeesByDay));
    }

    private static int[] CalculateDailyTargets(
        IReadOnlyList<int> requirements,
        int employeeCount)
    {
        var totalWorkingDays = employeeCount * WorkingDaysPerWeek;
        var targets = new int[DaysPerWeek];

        // Staffing requirements are best-effort targets.
        // Every available working day is allocated, prioritising
        // days with the largest unmet requirement.
        for (var slot = 0; slot < totalWorkingDays; slot++)
        {
            var dayIndex = Enumerable
                .Range(0, DaysPerWeek)
                .Where(index => targets[index] < employeeCount)
                .OrderByDescending(index =>
                    Math.Max(0, requirements[index] - targets[index]))
                .ThenBy(index => targets[index])
                .ThenBy(index => index)
                .FirstOrDefault(-1);

            if (dayIndex == -1)
                throw new InvalidOperationException(
                    "Unable to distribute all employee working days.");

            targets[dayIndex]++;
        }

        return targets;
    }

    private static List<WorkingPattern> GetValidPatterns(
        Guid employeeIdentifier,
        DateOnly weekStartDate,
        IReadOnlyDictionary<Guid, IReadOnlySet<DateOnly>> adjacentWeekWorkingDays)
    {
        var patterns = new List<WorkingPattern>();

        for (var firstDayOff = 0;
             firstDayOff < DaysPerWeek;
             firstDayOff++)
        {
            for (var secondDayOff = firstDayOff + 1;
                 secondDayOff < DaysPerWeek;
                 secondDayOff++)
            {
                var workingDays = Enumerable
                    .Range(0, DaysPerWeek)
                    .Select(day =>
                        day != firstDayOff && day != secondDayOff)
                    .ToArray();

                if (!HasValidConsecutiveWorkingDays(
                    employeeIdentifier,
                    weekStartDate,
                    workingDays,
                    adjacentWeekWorkingDays))
                {
                    continue;
                }

                patterns.Add(new WorkingPattern(
                    workingDays,
                    firstDayOff,
                    secondDayOff));
            }
        }

        return patterns;
    }

    private static bool HasValidConsecutiveWorkingDays(
        Guid employeeIdentifier,
        DateOnly weekStartDate,
        IReadOnlyList<bool> generatedWorkingDays,
        IReadOnlyDictionary<Guid, IReadOnlySet<DateOnly>> adjacentWeekWorkingDays)
    {
        var consecutiveDays = 0;

        for (var offset = -DaysPerWeek;
             offset < DaysPerWeek * 2;
             offset++)
        {
            var date = weekStartDate.AddDays(offset);

            bool isWorking;

            if (offset >= 0 && offset < DaysPerWeek)
            {
                isWorking = generatedWorkingDays[offset];
            }
            else
            {
                isWorking =
                    adjacentWeekWorkingDays.TryGetValue(
                        employeeIdentifier,
                        out var employeeWorkingDays)
                    && employeeWorkingDays.Contains(date);
            }

            consecutiveDays = isWorking
                ? consecutiveDays + 1
                : 0;

            if (consecutiveDays > MaxConsecutiveWorkingDays)
                return false;
        }

        return true;
    }

    private static bool[,] AssignWorkingDays(
        IReadOnlyList<List<WorkingPattern>> validPatterns,
        IReadOnlyList<int> dailyTargets,
        DateOnly weekStartDate)
    {
        var employeeCount = validPatterns.Count;

        var dailyLoads = new int[DaysPerWeek];

        var selectedPatterns = new WorkingPattern[employeeCount];

        // Rotate the employee ordering between weeks to reduce
        // systematic preference for employees appearing first.
        var rotation = weekStartDate.DayNumber % employeeCount;

        var employeeOrder = Enumerable
            .Range(0, employeeCount)
            .OrderBy(index =>
                (index - rotation + employeeCount) % employeeCount)
            .ToList();

        // Initially choose the pattern that best improves daily staffing.
        foreach (var employeeIndex in employeeOrder)
        {
            var selectedPattern = validPatterns[employeeIndex]
                .OrderBy(pattern =>
                    CalculateCostAfterAdding(
                        dailyLoads,
                        pattern,
                        dailyTargets))
                .ThenBy(pattern =>
                    GetPatternRotationScore(
                        pattern,
                        employeeIndex,
                        weekStartDate))
                .First();

            selectedPatterns[employeeIndex] = selectedPattern;

            AddPattern(dailyLoads, selectedPattern, 1);
        }

        // Improve the overall daily distribution by changing individual
        // employees' valid day-off combinations where that reduces the
        // total difference from the desired daily staffing targets.
        var improved = true;

        while (improved)
        {
            improved = false;

            foreach (var employeeIndex in employeeOrder)
            {
                var currentPattern = selectedPatterns[employeeIndex];

                var currentCost = CalculateCostAfterReplacing(
                    dailyLoads,
                    currentPattern,
                    currentPattern,
                    dailyTargets);

                var bestPattern = currentPattern;
                var bestCost = currentCost;

                foreach (var candidate in validPatterns[employeeIndex])
                {
                    var candidateCost = CalculateCostAfterReplacing(
                        dailyLoads,
                        currentPattern,
                        candidate,
                        dailyTargets);

                    if (candidateCost >= bestCost)
                        continue;

                    bestCost = candidateCost;
                    bestPattern = candidate;
                }

                if (ReferenceEquals(bestPattern, currentPattern))
                    continue;

                AddPattern(dailyLoads, currentPattern, -1);
                AddPattern(dailyLoads, bestPattern, 1);

                selectedPatterns[employeeIndex] = bestPattern;
                improved = true;
            }
        }

        var workingDays = new bool[employeeCount, DaysPerWeek];

        for (var employeeIndex = 0;
             employeeIndex < employeeCount;
             employeeIndex++)
        {
            for (var dayIndex = 0;
                 dayIndex < DaysPerWeek;
                 dayIndex++)
            {
                workingDays[employeeIndex, dayIndex] =
                    selectedPatterns[employeeIndex].WorkingDays[dayIndex];
            }
        }

        return workingDays;
    }

    private static int CalculateCostAfterAdding(
        IReadOnlyList<int> dailyLoads,
        WorkingPattern pattern,
        IReadOnlyList<int> targets)
    {
        var cost = 0;

        for (var dayIndex = 0; dayIndex < DaysPerWeek; dayIndex++)
        {
            var load = dailyLoads[dayIndex]
                + (pattern.WorkingDays[dayIndex] ? 1 : 0);

            var difference = load - targets[dayIndex];

            cost += difference * difference;
        }

        return cost;
    }

    private static int CalculateCostAfterReplacing(
        IReadOnlyList<int> dailyLoads,
        WorkingPattern currentPattern,
        WorkingPattern candidatePattern,
        IReadOnlyList<int> targets)
    {
        var cost = 0;

        for (var dayIndex = 0; dayIndex < DaysPerWeek; dayIndex++)
        {
            var load = dailyLoads[dayIndex]
                - (currentPattern.WorkingDays[dayIndex] ? 1 : 0)
                + (candidatePattern.WorkingDays[dayIndex] ? 1 : 0);

            var difference = load - targets[dayIndex];

            cost += difference * difference;
        }

        return cost;
    }

    private static void AddPattern(
        int[] dailyLoads,
        WorkingPattern pattern,
        int value)
    {
        for (var dayIndex = 0; dayIndex < DaysPerWeek; dayIndex++)
        {
            if (pattern.WorkingDays[dayIndex])
                dailyLoads[dayIndex] += value;
        }
    }

    private static int GetPatternRotationScore(
        WorkingPattern pattern,
        int employeeIndex,
        DateOnly weekStartDate)
    {
        var rotation = (employeeIndex + weekStartDate.DayNumber) % DaysPerWeek;

        var firstDayScore =
            (pattern.FirstDayOff - rotation + DaysPerWeek) % DaysPerWeek;

        var secondDayScore =
            (pattern.SecondDayOff - rotation + DaysPerWeek) % DaysPerWeek;

        return firstDayScore * DaysPerWeek + secondDayScore;
    }

    private sealed record WorkingPattern(
        bool[] WorkingDays,
        int FirstDayOff,
        int SecondDayOff);
}