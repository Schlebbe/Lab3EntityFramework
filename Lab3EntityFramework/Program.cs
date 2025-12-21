using Lab3EntityFramework.Data;
using Lab3EntityFramework.Models;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;
using System.Globalization;

namespace Lab3EntityFramework
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var option = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("What would you like to do?")
                    .PageSize(10)
                    .MoreChoicesText("[grey](Move up and down to reveal more options)[/]")
                    .AddChoices(new[] {
                        "View all students", "View all students in specific class", "Add student", "View staff", "Add staff", "Exit"
                    }));

            using (var context = new SchoolDbContext())
            {
                switch (option)
                {
                    case "View all students":
                        ViewAllStudents(context);
                        Console.WriteLine("Press any key to continue...");
                        Console.ReadKey();
                        Console.Clear();
                        Main(args);
                        break;
                    case "View all students in specific class":
                        ViewStudentsInClass(context);
                        Console.WriteLine("Press any key to continue...");
                        Console.ReadKey();
                        Console.Clear();
                        Main(args);
                        break;
                    case "Add student":
                        AddStudent(context);
                        Console.WriteLine("Press any key to continue...");
                        Console.ReadKey();
                        Console.Clear();
                        Main(args);
                        break;
                    case "View staff":
                        ViewAllStaff(context);
                        Console.WriteLine("Press any key to continue...");
                        Console.ReadKey();
                        Console.Clear();
                        Main(args);
                        break;
                    case "Add staff":
                        AddStaff(context);
                        Console.WriteLine("Press any key to continue...");
                        Console.ReadKey();
                        Console.Clear();
                        Main(args);
                        break;
                    case "Exit":
                        return;
                }
            }
        }

        private static void ViewAllStudents(SchoolDbContext context)
        {
            PromptSortOrder(out var option, out var sortOrder);

            var students = new List<Student>();
            if (option == "First name")
            {
                students = sortOrder == "Ascending"
                    ? context.Students.OrderBy(s => s.FirstName).ToList()
                    : context.Students.OrderByDescending(s => s.FirstName).ToList();
            }
            else if (option == "Last name")
            {
                students = sortOrder == "Ascending"
                    ? context.Students.OrderBy(s => s.LastName).ToList()
                    : context.Students.OrderByDescending(s => s.LastName).ToList();
            }

            PrintStudents(students);
        }

        private static void ViewStudentsInClass(SchoolDbContext context)
        {
            var selectedClass = AnsiConsole.Prompt(
                new SelectionPrompt<Class>()
                    .Title("Select a [green]class[/]:")
                    .PageSize(10)
                    .MoreChoicesText("[grey](Move up and down to reveal more classes)[/]")
                    .UseConverter(c => c.ClassName)
                    .AddChoices(context.Classes.Include(c => c.Students).ToList()));

            PromptSortOrder(out var option, out var sortOrder);

            var sortedStudents = new List<Student>();
            if (option == "First name")
            {
                sortedStudents = sortOrder == "Ascending"
                    ? selectedClass.Students.OrderBy(s => s.FirstName).ToList()
                    : selectedClass.Students.OrderByDescending(s => s.FirstName).ToList();
            }
            else if (option == "Last name")
            {
                sortedStudents = sortOrder == "Ascending"
                    ? selectedClass.Students.OrderBy(s => s.LastName).ToList()
                    : selectedClass.Students.OrderByDescending(s => s.LastName).ToList();
            }

            PrintStudents(sortedStudents);
        }

        private static void ViewAllStaff(SchoolDbContext context)
        {
            var roles = context.Staff
                .Select(s => s.Role)
                .Distinct()
                .OrderBy(r => r)
                .ToList();

            roles.Insert(0, "All");

            var selectedRole = AnsiConsole.Prompt(
                        new SelectionPrompt<string>()
                            .Title($"Select a [green]Role[/] to view:")
                            .PageSize(10)
                            .MoreChoicesText("[grey](Move up and down to reveal more classes)[/]")
                            .AddChoices(roles));

            var table = new Table();
            table.AddColumns("[green]Staff ID[/]", "[green]First Name[/]", "[green]Last Name[/]", "[green]Role[/]");
            foreach (var s in context.Staff.Where(s => selectedRole == "All" || s.Role.ToLower() == selectedRole.ToLower()))
            {
                table.AddRow(s.StaffId.ToString(), s.FirstName, s.LastName, s.Role);
            }
            AnsiConsole.Write(table);
        }

        private static void AddStaff(SchoolDbContext context)
        {
            var staffToAdd = new Staff();
            var firstName = AnsiConsole.Ask<string>("Enter the [green]first name[/]:");
            var lastName = AnsiConsole.Ask<string>("Enter the [green]last name[/]:");
            var role = AnsiConsole.Ask<string>("Enter the staff [green]Role[/]:");

            staffToAdd.FirstName = firstName;
            staffToAdd.LastName = lastName;
            staffToAdd.Role = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(role);

            if (role.ToLower() == "teacher")
            {
                var addToClass = AnsiConsole.Prompt(
                    new TextPrompt<bool>($"Would you like to add [blue]{firstName}[/] to a class?:")
                        .AddChoice(true)
                        .AddChoice(false)
                        .DefaultValue(true)
                        .WithConverter(choice => choice ? "y" : "n"));

                if (addToClass)
                {
                    var selectedClass = AnsiConsole.Prompt(
                        new SelectionPrompt<Class>()
                            .Title($"Select a [green]class[/] to add/update [blue]{firstName}[/] to:")
                            .PageSize(10)
                            .MoreChoicesText("[grey](Move up and down to reveal more classes)[/]")
                            .UseConverter(c => c.ClassName)
                            .AddChoices(context.Classes.Include(c => c.Students).ToList()));

                    selectedClass.Teacher = staffToAdd;
                    context.Update(selectedClass);
                }
            }

            context.Add(staffToAdd);
            context.SaveChanges();
        }

        private static void AddStudent(SchoolDbContext context)
        {
            var firstName = AnsiConsole.Ask<string>("Enter the [green]first name[/]:");
            var lastName = AnsiConsole.Ask<string>("Enter the [green]last name[/]:");
            var personalNumber = AnsiConsole.Ask<string>("Enter the [green]personal number[/]:");

            var selectedClass = AnsiConsole.Prompt(
                new SelectionPrompt<Class>()
                    .Title("Select a [green]class[/]:")
                    .PageSize(10)
                    .MoreChoicesText("[grey](Move up and down to reveal more classes)[/]")
                    .UseConverter(c => c.ClassName)
                    .AddChoices(context.Classes.ToList()));

            context.Add(new Student
            {
                FirstName = firstName,
                LastName = lastName,
                PersonalNumber = personalNumber,
                ClassId = selectedClass.ClassId
            });

            context.SaveChanges();
        }

        private static void PromptSortOrder(out string option, out string sortOrder)
        {
            option = AnsiConsole.Prompt(
                            new SelectionPrompt<string>()
                                .Title("Sort the students by:")
                                .PageSize(10)
                                .MoreChoicesText("[grey](Move up and down to reveal more options)[/]")
                                .AddChoices(new[] {
                        "First name", "Last name"
                                }));

            sortOrder = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("Select sort order:")
                    .PageSize(10)
                    .MoreChoicesText("[grey](Move up and down to reveal more options)[/]")
                    .AddChoices(new[] {
                        "Ascending", "Descending"
                    }));
        }

        private static void PrintStudents(ICollection<Student> students)
        {
            var table = new Table();
            table.AddColumns("[green]Student ID[/]", "[green]First Name[/]", "[green]Last Name[/]", "[green]Personal Number[/]", "[green]Class ID[/]");
            foreach (var s in students)
            {
                table.AddRow(s.StudentId.ToString(), s.FirstName, s.LastName, s.PersonalNumber, s.ClassId.ToString());
            }
            AnsiConsole.Write(table);
        }
    }
}
