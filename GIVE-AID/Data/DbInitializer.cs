using GiveAid.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GiveAid.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(ApplicationDbContext context, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            await context.Database.EnsureCreatedAsync();

            // Ensure ChatMessages table exists in SQLite or SQL Server
            try
            {
                if (context.Database.IsSqlite())
                {
                    await context.Database.ExecuteSqlRawAsync(@"
                        CREATE TABLE IF NOT EXISTS ""ChatMessages"" (
                            ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_ChatMessages"" PRIMARY KEY AUTOINCREMENT,
                            ""SenderId"" TEXT NOT NULL,
                            ""ReceiverId"" TEXT NOT NULL,
                            ""Message"" TEXT NOT NULL,
                            ""IsRead"" INTEGER NOT NULL DEFAULT 0,
                            ""SentAt"" TEXT NOT NULL,
                            CONSTRAINT ""FK_ChatMessages_AspNetUsers_SenderId"" FOREIGN KEY (""SenderId"") REFERENCES ""AspNetUsers"" (""Id"") ON DELETE RESTRICT,
                            CONSTRAINT ""FK_ChatMessages_AspNetUsers_ReceiverId"" FOREIGN KEY (""ReceiverId"") REFERENCES ""AspNetUsers"" (""Id"") ON DELETE RESTRICT
                        );
                    ");
                }
                else if (context.Database.IsSqlServer())
                {
                    await context.Database.ExecuteSqlRawAsync(@"
                        IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ChatMessages')
                        BEGIN
                            CREATE TABLE [ChatMessages] (
                                [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ChatMessages] PRIMARY KEY,
                                [SenderId] NVARCHAR(450) NOT NULL,
                                [ReceiverId] NVARCHAR(450) NOT NULL,
                                [Message] NVARCHAR(2000) NOT NULL,
                                [IsRead] BIT NOT NULL DEFAULT 0,
                                [SentAt] DATETIME2 NOT NULL,
                                CONSTRAINT [FK_ChatMessages_AspNetUsers_SenderId] FOREIGN KEY ([SenderId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
                                CONSTRAINT [FK_ChatMessages_AspNetUsers_ReceiverId] FOREIGN KEY ([ReceiverId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
                            );
                        END
                    ");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Chat table initialization notice: {ex.Message}");
            }

            // 1. Roles Setup
            string[] roles = new[] { "Admin", "User" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 2. Admin User Setup (admin@giveaid.org)
            string adminEmail = "admin@giveaid.org";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    FirstName = "System",
                    LastName = "Administrator",
                    Occupation = "Platform Director",
                    Organization = "Give-AID HQ",
                    Qualification = "M.Sc. Social Administration",
                    City = "New York",
                    Address = "100 Humanitarian Way",
                    CreatedAt = DateTime.UtcNow.AddDays(-365)
                };
                await userManager.CreateAsync(adminUser, "Admin@123");
            }
            else
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(adminUser);
                await userManager.ResetPasswordAsync(adminUser, token, "Admin@123");
            }
            if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }

            // Also seed user's own email as Admin (zohaibshakil.memon@gmail.com)
            string ownerEmail = "zohaibshakil.memon@gmail.com";
            var ownerUser = await userManager.FindByEmailAsync(ownerEmail);
            if (ownerUser == null)
            {
                ownerUser = new ApplicationUser
                {
                    UserName = ownerEmail,
                    Email = ownerEmail,
                    EmailConfirmed = true,
                    FirstName = "Zohaib",
                    LastName = "Memon",
                    Occupation = "Platform Executive",
                    Organization = "Give-AID HQ",
                    Qualification = "Administrator",
                    City = "New York",
                    Address = "100 Humanitarian Way",
                    CreatedAt = DateTime.UtcNow
                };
                await userManager.CreateAsync(ownerUser, "Admin@123");
            }
            else
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(ownerUser);
                await userManager.ResetPasswordAsync(ownerUser, token, "Admin@123");
            }
            if (!await userManager.IsInRoleAsync(ownerUser, "Admin"))
            {
                await userManager.AddToRoleAsync(ownerUser, "Admin");
            }

            // 3. Normal User Accounts (user@giveaid.org & donor@example.com)
            string userEmail = "user@giveaid.org";
            var demoUser = await userManager.FindByEmailAsync(userEmail);
            if (demoUser == null)
            {
                demoUser = new ApplicationUser
                {
                    UserName = userEmail,
                    Email = userEmail,
                    EmailConfirmed = true,
                    FirstName = "Jane",
                    LastName = "Doe",
                    Occupation = "Software Engineer",
                    Organization = "TechCorp",
                    Qualification = "B.S. Computer Science",
                    City = "San Francisco",
                    Address = "456 Innovation Blvd",
                    Gender = "Female",
                    DateOfBirth = new DateTime(1994, 5, 15),
                    CreatedAt = DateTime.UtcNow.AddDays(-120)
                };
                await userManager.CreateAsync(demoUser, "User@123");
            }
            else
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(demoUser);
                await userManager.ResetPasswordAsync(demoUser, token, "User@123");
            }
            if (!await userManager.IsInRoleAsync(demoUser, "User"))
            {
                await userManager.AddToRoleAsync(demoUser, "User");
            }

            string donorEmail = "donor@example.com";
            var donorUser = await userManager.FindByEmailAsync(donorEmail);
            if (donorUser == null)
            {
                donorUser = new ApplicationUser
                {
                    UserName = donorEmail,
                    Email = donorEmail,
                    EmailConfirmed = true,
                    FirstName = "Alex",
                    LastName = "Donor",
                    Occupation = "Philanthropist",
                    Organization = "Global Care",
                    Qualification = "Master of Arts",
                    City = "Chicago",
                    Address = "789 Charity Ave",
                    CreatedAt = DateTime.UtcNow
                };
                await userManager.CreateAsync(donorUser, "User@123");
            }
            else
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(donorUser);
                await userManager.ResetPasswordAsync(donorUser, token, "User@123");
            }
            if (!await userManager.IsInRoleAsync(donorUser, "User"))
            {
                await userManager.AddToRoleAsync(donorUser, "User");
            }

            // 4. Seed NGOs if empty
            if (!context.NGOs.Any())
            {
                var ngos = new List<NGO>
                {
                    new NGO
                    {
                        Name = "Hope Foundation International",
                        Email = "contact@hopefoundation.org",
                        Phone = "+1 (555) 234-5678",
                        Website = "https://hopefoundation.example.org",
                        Address = "12 Harmony Avenue",
                        City = "Chicago",
                        Description = "Hope Foundation International provides global emergency relief, clean water, healthcare access, and education for vulnerable communities worldwide.",
                        Mission = "Connecting compassionate donors with frontline humanitarian workers to uplift underserved populations.",
                        LogoPath = "https://images.unsplash.com/photo-1593113598332-cd288d649433?w=300&q=80",
                        CreatedAt = DateTime.UtcNow.AddDays(-200)
                    },
                    new NGO
                    {
                        Name = "Global Relief Alliance",
                        Email = "info@globalrelief.org",
                        Phone = "+1 (555) 876-5432",
                        Website = "https://globalrelief.example.org",
                        Address = "88 Unity Street",
                        City = "Boston",
                        Description = "Global Relief Alliance responds immediately to natural disasters, armed conflicts, and food crises with urgent medical aid and shelter.",
                        Mission = "Delivering rapid, life-saving assistance whenever and wherever disaster strikes.",
                        LogoPath = "https://images.unsplash.com/photo-1532629345422-7515f3d16bb0?w=300&q=80",
                        CreatedAt = DateTime.UtcNow.AddDays(-180)
                    },
                    new NGO
                    {
                        Name = "Child Bright Future Trust",
                        Email = "support@childbright.org",
                        Phone = "+1 (555) 345-6789",
                        Website = "https://childbright.example.org",
                        Address = "45 Education Lane",
                        City = "Seattle",
                        Description = "Dedicated to eliminating childhood literacy barriers, providing school supplies, daily meals, and scholarships for impoverished children.",
                        Mission = "Ensuring every child has equal access to quality education, nutrition, and a safe learning environment.",
                        LogoPath = "https://images.unsplash.com/photo-1488521787991-ed7bbaae773c?w=300&q=80",
                        CreatedAt = DateTime.UtcNow.AddDays(-150)
                    },
                    new NGO
                    {
                        Name = "Senior Haven Network",
                        Email = "help@seniorhaven.org",
                        Phone = "+1 (555) 987-1234",
                        Website = "https://seniorhaven.example.org",
                        Address = "300 Peaceful Oaks Dr",
                        City = "Denver",
                        Description = "Providing dignified healthcare, housing, companionship, and nutrition programs for low-income senior citizens.",
                        Mission = "Honoring older adults by preserving their dignity, health, and sense of community.",
                        LogoPath = "https://images.unsplash.com/photo-1516321318423-f06f85e504b3?w=300&q=80",
                        CreatedAt = DateTime.UtcNow.AddDays(-120)
                    },
                    new NGO
                    {
                        Name = "EmpowerWomen Global Initiative",
                        Email = "info@empowerwomen.org",
                        Phone = "+1 (555) 654-3210",
                        Website = "https://empowerwomen.example.org",
                        Address = "72 Progress Way",
                        City = "Atlanta",
                        Description = "Promoting women's economic independence through vocational training, micro-grants, healthcare, and leadership programs.",
                        Mission = "Transforming communities by empowering women with skill development and financial autonomy.",
                        LogoPath = "https://images.unsplash.com/photo-1573496359142-b8d87734a5a2?w=300&q=80",
                        CreatedAt = DateTime.UtcNow.AddDays(-90)
                    }
                };
                context.NGOs.AddRange(ngos);
                await context.SaveChangesAsync();
            }

            // 5. Seed Partners if empty
            if (!context.Partners.Any())
            {
                var partners = new List<Partner>
                {
                    new Partner
                    {
                        Name = "TechForGood Global",
                        Description = "Providing cloud technology, infrastructure, and pro-bono software development.",
                        WebsiteUrl = "https://techforgood.example.com",
                        LogoPath = "https://images.unsplash.com/photo-1618005182384-a83a8bd57fbe?w=200&q=80",
                        DisplayOrder = 1
                    },
                    new Partner
                    {
                        Name = "HealthFirst International",
                        Description = "Donating pharmaceutical supplies, medical instruments, and volunteer doctor hours.",
                        WebsiteUrl = "https://healthfirst.example.com",
                        LogoPath = "https://images.unsplash.com/photo-1505751172876-fa1923c5c528?w=200&q=80",
                        DisplayOrder = 2
                    },
                    new Partner
                    {
                        Name = "Apex Eco Solutions",
                        Description = "Supplying solar power systems, water purification units, and sustainable tech.",
                        WebsiteUrl = "https://apexeco.example.com",
                        LogoPath = "https://images.unsplash.com/photo-1542601906990-b4d3fb778b09?w=200&q=80",
                        DisplayOrder = 3
                    },
                    new Partner
                    {
                        Name = "Unity Bank Foundation",
                        Description = "Matching donor contributions up to $500,000 annually for emergency relief funds.",
                        WebsiteUrl = "https://unitybank.example.com",
                        LogoPath = "https://images.unsplash.com/photo-1559526324-4b87b5e36e44?w=200&q=80",
                        DisplayOrder = 4
                    },
                    new Partner
                    {
                        Name = "Horizon Logistics",
                        Description = "Providing worldwide cargo transport and emergency supply chain management.",
                        WebsiteUrl = "https://horizonlogistics.example.com",
                        LogoPath = "https://images.unsplash.com/photo-1586528116311-ad8dd3c8310d?w=200&q=80",
                        DisplayOrder = 5
                    },
                    new Partner
                    {
                        Name = "Global Media Group",
                        Description = "Amplifying humanitarian campaigns across worldwide broadcasting networks.",
                        WebsiteUrl = "https://globalmedia.example.com",
                        LogoPath = "https://images.unsplash.com/photo-1585829365295-ab7cd400c167?w=200&q=80",
                        DisplayOrder = 6
                    }
                };
                context.Partners.AddRange(partners);
                await context.SaveChangesAsync();
            }

            // 6. Seed Causes if empty
            if (!context.Causes.Any())
            {
                var causes = new List<Cause>
                {
                    new Cause
                    {
                        Name = "Emergency Flood Relief & Food Supply",
                        Category = "Emergency Relief",
                        Description = "Disaster strike victims urgently need clean drinking water, emergency rations, waterproof tents, and medical hygiene kits.",
                        GoalAmount = 100000m,
                        AmountRaised = 68450m,
                        ImagePath = "https://images.unsplash.com/photo-1547683905-f686c993aae5?w=600&q=80"
                    },
                    new Cause
                    {
                        Name = "School Supplies & Meals for Children",
                        Category = "Children",
                        Description = "Providing annual learning materials, school uniforms, and nutritious daily hot lunches to over 2,500 children in impoverished areas.",
                        GoalAmount = 50000m,
                        AmountRaised = 39200m,
                        ImagePath = "https://images.unsplash.com/photo-1488521787991-ed7bbaae773c?w=600&q=80"
                    },
                    new Cause
                    {
                        Name = "Higher Education & Tech Scholarships",
                        Category = "Education",
                        Description = "Sponsoring talented low-income youth through full university tuition, laptops, and mentorship programs in STEM fields.",
                        GoalAmount = 75000m,
                        AmountRaised = 41000m,
                        ImagePath = "https://images.unsplash.com/photo-1523240795612-9a054b0db644?w=600&q=80"
                    },
                    new Cause
                    {
                        Name = "Mobility Equipment for Disabled Persons",
                        Category = "Disabled Persons",
                        Description = "Distributing motorized wheelchairs, prosthetic devices, and hearing aids to restore freedom of movement and dignity.",
                        GoalAmount = 40000m,
                        AmountRaised = 28500m,
                        ImagePath = "https://images.unsplash.com/photo-1576765608535-5f04d1e3f289?w=600&q=80"
                    },
                    new Cause
                    {
                        Name = "Women Micro-Entrepreneurship Fund",
                        Category = "Women",
                        Description = "Providing seed micro-grants, financial literacy training, and equipment to women starting small agricultural and craft businesses.",
                        GoalAmount = 60000m,
                        AmountRaised = 47800m,
                        ImagePath = "https://images.unsplash.com/photo-1573496359142-b8d87734a5a2?w=600&q=80"
                    },
                    new Cause
                    {
                        Name = "Youth Skill Development & Vocational Training",
                        Category = "Youth",
                        Description = "Training unemployed young adults in digital skills, electrical maintenance, welding, and carpentry for sustainable employment.",
                        GoalAmount = 45000m,
                        AmountRaised = 21000m,
                        ImagePath = "https://images.unsplash.com/photo-1531482615713-2afd69097998?w=600&q=80"
                    },
                    new Cause
                    {
                        Name = "Elderly Healthcare & Living Assistance",
                        Category = "Elderly",
                        Description = "Funding medical checkups, essential prescription medication, and home care visits for lonely and low-income senior citizens.",
                        GoalAmount = 35000m,
                        AmountRaised = 29400m,
                        ImagePath = "https://images.unsplash.com/photo-1516321318423-f06f85e504b3?w=600&q=80"
                    },
                    new Cause
                    {
                        Name = "Mobile Rural Health Clinic Outreach",
                        Category = "Healthcare",
                        Description = "Equipping mobile medical vans to deliver free primary healthcare, vaccinations, and maternity services to remote villages.",
                        GoalAmount = 85000m,
                        AmountRaised = 62300m,
                        ImagePath = "https://images.unsplash.com/photo-1584515979956-d9f6e5d09982?w=600&q=80"
                    }
                };
                context.Causes.AddRange(causes);
                await context.SaveChangesAsync();
            }

            // 7. Seed Programmes if empty
            if (!context.Programmes.Any())
            {
                var ngoList = await context.NGOs.ToListAsync();
                int defaultNgoId = ngoList.FirstOrDefault()?.Id ?? 1;

                var programmes = new List<Programme>
                {
                    new Programme
                    {
                        Title = "National Child Health & Vaccination Drive",
                        NGOId = ngoList.ElementAtOrDefault(2)?.Id ?? defaultNgoId,
                        Category = "Children",
                        Description = "A nationwide campaign to vaccinate over 10,000 children against preventable diseases while providing free pediatric checkups.",
                        StartDate = DateTime.UtcNow.AddDays(10),
                        EndDate = DateTime.UtcNow.AddDays(15),
                        Location = "Community Health Center, Chicago, IL",
                        MaxParticipants = 250,
                        ImagePath = "https://images.unsplash.com/photo-1584515979956-d9f6e5d09982?w=600&q=80"
                    },
                    new Programme
                    {
                        Title = "Women Digital Skills & Coding Bootcamp",
                        NGOId = ngoList.ElementAtOrDefault(4)?.Id ?? defaultNgoId,
                        Category = "Women",
                        Description = "An intensive 4-week coding bootcamp equipping women with web development, digital literacy, and career mentorship.",
                        StartDate = DateTime.UtcNow.AddDays(20),
                        EndDate = DateTime.UtcNow.AddDays(48),
                        Location = "Tech Hub Institute, Atlanta, GA",
                        MaxParticipants = 100,
                        ImagePath = "https://images.unsplash.com/photo-1531482615713-2afd69097998?w=600&q=80"
                    },
                    new Programme
                    {
                        Title = "Disability Adaptive Sports & Wellness Fest",
                        NGOId = ngoList.ElementAtOrDefault(0)?.Id ?? defaultNgoId,
                        Category = "Disabled",
                        Description = "An inclusive weekend featuring adaptive athletics, wheelchair sports, wellness seminars, and community fellowship.",
                        StartDate = DateTime.UtcNow.AddDays(30),
                        EndDate = DateTime.UtcNow.AddDays(32),
                        Location = "Civic Sports Complex, Boston, MA",
                        MaxParticipants = 150,
                        ImagePath = "https://images.unsplash.com/photo-1576765608535-5f04d1e3f289?w=600&q=80"
                    },
                    new Programme
                    {
                        Title = "Senior Companionship & Health Fair",
                        NGOId = ngoList.ElementAtOrDefault(3)?.Id ?? defaultNgoId,
                        Category = "Elderly",
                        Description = "Bringing together medical volunteers and seniors for health screenings, eye examinations, nutritious food baskets, and social activities.",
                        StartDate = DateTime.UtcNow.AddDays(5),
                        EndDate = DateTime.UtcNow.AddDays(6),
                        Location = "Golden Years Recreation Center, Denver, CO",
                        MaxParticipants = 120,
                        ImagePath = "https://images.unsplash.com/photo-1516321318423-f06f85e504b3?w=600&q=80"
                    },
                    new Programme
                    {
                        Title = "Youth Eco-Leadership Summit",
                        NGOId = ngoList.ElementAtOrDefault(1)?.Id ?? defaultNgoId,
                        Category = "Youth",
                        Description = "Training young environmental leaders in sustainable forestry, climate action, community gardening, and eco-advocacy.",
                        StartDate = DateTime.UtcNow.AddDays(14),
                        EndDate = DateTime.UtcNow.AddDays(17),
                        Location = "Metropolitan Botanical Center, Seattle, WA",
                        MaxParticipants = 200,
                        ImagePath = "https://images.unsplash.com/photo-1542601906990-b4d3fb778b09?w=600&q=80"
                    },
                    new Programme
                    {
                        Title = "Emergency First-Responder Volunteer Training",
                        NGOId = ngoList.ElementAtOrDefault(1)?.Id ?? defaultNgoId,
                        Category = "Emergency Relief",
                        Description = "Hands-on disaster response training covering CPR, search & rescue basics, emergency shelter setup, and crisis logistics.",
                        StartDate = DateTime.UtcNow.AddDays(25),
                        EndDate = DateTime.UtcNow.AddDays(27),
                        Location = "Global Training Center, New York, NY",
                        MaxParticipants = 80,
                        ImagePath = "https://images.unsplash.com/photo-1547683905-f686c993aae5?w=600&q=80"
                    }
                };
                context.Programmes.AddRange(programmes);
                await context.SaveChangesAsync();
            }

            // 8. Seed Gallery Images if empty
            if (!context.GalleryImages.Any())
            {
                var gallery = new List<GalleryImage>
                {
                    new GalleryImage
                    {
                        Title = "Clean Water Facility Opening",
                        Description = "Inauguration of solar-powered water filtration well serving 500 families.",
                        ImagePath = "https://images.unsplash.com/photo-1509099836639-18ba1795216d?w=600&q=80",
                        Category = "Healthcare",
                        DisplayOrder = 1
                    },
                    new GalleryImage
                    {
                        Title = "Child Literacy Class in Session",
                        Description = "Volunteers distributing textbooks and backpacks to bright young students.",
                        ImagePath = "https://images.unsplash.com/photo-1488521787991-ed7bbaae773c?w=600&q=80",
                        Category = "Education",
                        DisplayOrder = 2
                    },
                    new GalleryImage
                    {
                        Title = "Emergency Relief Distribution",
                        Description = "Distributing food kits and clean water following severe coastal flooding.",
                        ImagePath = "https://images.unsplash.com/photo-1469571486292-0ba58a3f068b?w=600&q=80",
                        Category = "Emergency Relief",
                        DisplayOrder = 3
                    },
                    new GalleryImage
                    {
                        Title = "Women Micro-Business Workshop",
                        Description = "Graduates celebrating completion of financial planning and tailoring courses.",
                        ImagePath = "https://images.unsplash.com/photo-1573496359142-b8d87734a5a2?w=600&q=80",
                        Category = "Women",
                        DisplayOrder = 4
                    },
                    new GalleryImage
                    {
                        Title = "Mobile Dental & Eye Care",
                        Description = "Doctors offering free examinations and glasses for senior citizens.",
                        ImagePath = "https://images.unsplash.com/photo-1584515979956-d9f6e5d09982?w=600&q=80",
                        Category = "Healthcare",
                        DisplayOrder = 5
                    },
                    new GalleryImage
                    {
                        Title = "Youth Tech Incubator Lab",
                        Description = "High school students developing mobile apps for community problem solving.",
                        ImagePath = "https://images.unsplash.com/photo-1523240795612-9a054b0db644?w=600&q=80",
                        Category = "Youth",
                        DisplayOrder = 6
                    }
                };
                context.GalleryImages.AddRange(gallery);
                await context.SaveChangesAsync();
            }

            // 9. Seed FAQs if empty
            if (!context.FAQs.Any())
            {
                var faqs = new List<FAQ>
                {
                    new FAQ
                    {
                        Question = "How does Give-AID ensure my donation reaches the cause?",
                        Answer = "Give-AID partners exclusively with verified NGOs and conducts rigorous financial audits. 100% of cause donations go directly toward designated welfare programs, with zero hidden administrative markups.",
                        Category = "Donation",
                        DisplayOrder = 1
                    },
                    new FAQ
                    {
                        Question = "Will I receive a receipt for tax deduction purposes?",
                        Answer = "Yes! Immediately after completing a donation, a formal tax-deductible digital receipt with a unique transaction ID is generated and emailed to your registered address.",
                        Category = "Donation",
                        DisplayOrder = 2
                    },
                    new FAQ
                    {
                        Question = "Can I register as a volunteer for upcoming programmes?",
                        Answer = "Absolutely. Browse our Programmes section, select any active event, and click 'Register Interest'. You will receive schedule updates and preparation instructions.",
                        Category = "Programmes",
                        DisplayOrder = 3
                    },
                    new FAQ
                    {
                        Question = "How can an NGO join Give-AID as an official partner?",
                        Answer = "NGOs can apply by submitting an official query or contact request with non-profit registration documentation. Our board reviews applications within 3 business days.",
                        Category = "NGO",
                        DisplayOrder = 4
                    },
                    new FAQ
                    {
                        Question = "Is my credit card information stored securely?",
                        Answer = "Give-AID strictly follows security guidelines. Full credit card numbers and CVV codes are NEVER stored on our servers. Only masked card numbers (last 4 digits) are recorded for transaction reference.",
                        Category = "User Account",
                        DisplayOrder = 5
                    },
                    new FAQ
                    {
                        Question = "How do I update my profile details?",
                        Answer = "Log into your account, navigate to User Dashboard > Profile, edit your details, and click 'Save Changes'.",
                        Category = "User Account",
                        DisplayOrder = 6
                    }
                };
                context.FAQs.AddRange(faqs);
                await context.SaveChangesAsync();
            }

            // 10. Seed About Us Sections if empty
            if (!context.AboutSections.Any())
            {
                var aboutSections = new List<AboutSection>
                {
                    new AboutSection
                    {
                        SectionKey = "WhatWeDo",
                        Title = "What We Do",
                        Subtitle = "Empowering Communities Through Transparent Humanitarian Action",
                        Content = "Give-AID is a centralized non-governmental platform designed to bridge the gap between compassionate individuals, verified non-profit organizations, and vulnerable populations. We host transparent causes, coordinate field volunteers, and ensure that every contribution generates verifiable impact."
                    },
                    new AboutSection
                    {
                        SectionKey = "Mission",
                        Title = "Our Mission & Vision",
                        Subtitle = "Together, We Can Make a Difference",
                        Content = "Our mission is to create a world where no human being is left behind due to poverty, disaster, or inequality. We empower local NGOs with digital donor reach while providing transparent tracking, immediate disaster mobilization, and sustainable community empowerment programs."
                    },
                    new AboutSection
                    {
                        SectionKey = "Achievements",
                        Title = "Our Achievements",
                        Subtitle = "Impact Milestones Reached Across the Globe",
                        Content = "Over the past 5 years, Give-AID has facilitated over $4.2 Million in direct humanitarian relief, supported 140+ verified NGO partner programs, educated 35,000 children, and provided emergency relief supplies to more than 120,000 flood and war-affected families."
                    },
                    new AboutSection
                    {
                        SectionKey = "CareerSummary",
                        Title = "Careers & Opportunities",
                        Subtitle = "Join a Team Dedicated to Global Social Impact",
                        Content = "We are always seeking passionate individuals, field coordinators, software engineers, and community organizers. Working at Give-AID means dedicating your daily energy toward solving meaningful human challenges."
                    },
                    new AboutSection
                    {
                        SectionKey = "SupportersSummary",
                        Title = "Our Supporters & Institutional Donors",
                        Subtitle = "Grateful for Strategic Corporate & Foundation Backing",
                        Content = "Give-AID relies on strategic alliances with international grantmakers, technology corporations, and healthcare institutions whose matched donations and technical resources expand our reach exponential times."
                    }
                };
                context.AboutSections.AddRange(aboutSections);
                await context.SaveChangesAsync();
            }

            // 11. Seed Team Members if empty
            if (!context.TeamMembers.Any())
            {
                var team = new List<TeamMember>
                {
                    new TeamMember
                    {
                        Name = "Dr. Eleanor Vance",
                        Role = "Executive Director & Founder",
                        Bio = "Former UN Humanitarian Affairs Officer with 18 years of field leadership experience across East Africa and South Asia.",
                        PhotoPath = "https://images.unsplash.com/photo-1573496359142-b8d87734a5a2?w=300&q=80",
                        DisplayOrder = 1
                    },
                    new TeamMember
                    {
                        Name = "Marcus Holloway",
                        Role = "Chief Operations Officer",
                        Bio = "Specialist in emergency supply chain management and rapid disaster response coordination.",
                        PhotoPath = "https://images.unsplash.com/photo-1560250097-0b93528c311a?w=300&q=80",
                        DisplayOrder = 2
                    },
                    new TeamMember
                    {
                        Name = "Aisha Rahman",
                        Role = "Head of Partner & NGO Relations",
                        Bio = "Dedicated to onboarding non-profits, ensuring governance compliance, and managing global field audits.",
                        PhotoPath = "https://images.unsplash.com/photo-1580489944761-15a19d654956?w=300&q=80",
                        DisplayOrder = 3
                    },
                    new TeamMember
                    {
                        Name = "Robert Chen",
                        Role = "Director of Technology & Innovation",
                        Bio = "Lead architect building scalable, secure digital donor platforms for social impact.",
                        PhotoPath = "https://images.unsplash.com/photo-1519085360753-af0119f7cbe7?w=300&q=80",
                        DisplayOrder = 4
                    }
                };
                context.TeamMembers.AddRange(team);
                await context.SaveChangesAsync();
            }

            // 12. Seed Supporters if empty
            if (!context.Supporters.Any())
            {
                var supporters = new List<Supporter>
                {
                    new Supporter
                    {
                        Name = "Global Heritage Foundation",
                        ContributionType = "Financial",
                        Description = "Providing multi-year institutional grant funding for maternal health clinics.",
                        LogoPath = "https://images.unsplash.com/photo-1559526324-4b87b5e36e44?w=200&q=80",
                        DisplayOrder = 1
                    },
                    new Supporter
                    {
                        Name = "Azure Cloud Philanthropy",
                        ContributionType = "Technical",
                        Description = "Donating enterprise cloud server infrastructure and data analytics suite.",
                        LogoPath = "https://images.unsplash.com/photo-1618005182384-a83a8bd57fbe?w=200&q=80",
                        DisplayOrder = 2
                    },
                    new Supporter
                    {
                        Name = "MedTech Worldwide",
                        ContributionType = "In-Kind",
                        Description = "Providing surgical equipment and mobile diagnostic ultrasound units.",
                        LogoPath = "https://images.unsplash.com/photo-1505751172876-fa1923c5c528?w=200&q=80",
                        DisplayOrder = 3
                    }
                };
                context.Supporters.AddRange(supporters);
                await context.SaveChangesAsync();
            }

            // 13. Seed Careers if empty
            if (!context.Careers.Any())
            {
                var careers = new List<Career>
                {
                    new Career
                    {
                        Title = "Field Relief Operations Manager",
                        Department = "Operations",
                        Location = "Geneva / Remote Field Deployment",
                        Type = "Full-time",
                        Description = "Lead local disaster response teams, coordinate emergency supply logistics, and interface with local authorities.",
                        Requirements = "5+ years in humanitarian logistics, fluency in English and French, willingness to deploy on short notice.",
                        PostedDate = DateTime.UtcNow.AddDays(-15)
                    },
                    new Career
                    {
                        Title = "Donor Relations & Community Officer",
                        Department = "Communications",
                        Location = "New York, USA",
                        Type = "Full-time",
                        Description = "Manage donor outreach, craft impactful campaign stories, and oversee donor appreciation workflows.",
                        Requirements = "B.A. in Communications or Marketing, strong writing skills, experience with non-profit CRMs.",
                        PostedDate = DateTime.UtcNow.AddDays(-10)
                    },
                    new Career
                    {
                        Title = "Youth Education Program Coordinator",
                        Department = "Programs",
                        Location = "Chicago, IL",
                        Type = "Volunteer",
                        Description = "Assist in organizing weekend literacy workshops and mentoring underprivileged youth.",
                        Requirements = "Passion for youth development, background in teaching or social work preferred.",
                        PostedDate = DateTime.UtcNow.AddDays(-5)
                    }
                };
                context.Careers.AddRange(careers);
                await context.SaveChangesAsync();
            }

            // 14. Seed Sample Donations if empty
            if (!context.Donations.Any())
            {
                var firstCause = await context.Causes.FirstOrDefaultAsync();
                if (firstCause != null)
                {
                    var donations = new List<Donation>
                    {
                        new Donation
                        {
                            UserId = demoUser.Id,
                            CauseId = firstCause.Id,
                            Amount = 250m,
                            PaymentMethod = "Credit Card",
                            CardHolderName = "Jane Doe",
                            MaskedCardNumber = "************4321",
                            LastFourDigits = "4321",
                            TransactionId = "DON-20260814-0001",
                            Status = "Successful",
                            DonorName = "Jane Doe",
                            DonorEmail = "user@giveaid.org",
                            DonorPhone = "+1 (555) 019-2834",
                            DonatedAt = DateTime.UtcNow.AddDays(-10)
                        },
                        new Donation
                        {
                            UserId = demoUser.Id,
                            CauseId = firstCause.Id,
                            Amount = 100m,
                            PaymentMethod = "Debit Card",
                            CardHolderName = "Jane Doe",
                            MaskedCardNumber = "************8899",
                            LastFourDigits = "8899",
                            TransactionId = "DON-20260814-0002",
                            Status = "Successful",
                            DonorName = "Jane Doe",
                            DonorEmail = "user@giveaid.org",
                            DonorPhone = "+1 (555) 019-2834",
                            DonatedAt = DateTime.UtcNow.AddDays(-3)
                        }
                    };
                    context.Donations.AddRange(donations);
                    await context.SaveChangesAsync();
                }
            }

            // 15. Seed Sample Queries & Replies if empty
            if (!context.Queries.Any())
            {
                var query1 = new Query
                {
                    UserId = demoUser.Id,
                    Subject = "Tax Receipt Request for Annual Tax Filing",
                    Category = "Donation",
                    Message = "Hello, I made two donations this month and need an itemized official summary for tax deduction purposes. Could you advise how to download this?",
                    Status = "Replied",
                    CreatedAt = DateTime.UtcNow.AddDays(-5),
                    UpdatedAt = DateTime.UtcNow.AddDays(-4)
                };
                context.Queries.Add(query1);
                await context.SaveChangesAsync();

                var reply1 = new QueryReply
                {
                    QueryId = query1.Id,
                    AdminUserId = adminUser.Id,
                    ReplyMessage = "Hello Jane, you can instantly download digital receipts from your User Dashboard under 'My Donations'. Each receipt contains your official transaction ID.",
                    RepliedAt = DateTime.UtcNow.AddDays(-4)
                };
                context.QueryReplies.Add(reply1);
                await context.SaveChangesAsync();
            }

            // 16. Refresh & Sync All Database Photos with Curated High-Res Unsplash Photos
            var allCauses = await context.Causes.ToListAsync();
            foreach (var c in allCauses)
            {
                if (c.Name.Contains("Flood") || c.Category == "Emergency Relief")
                    c.ImagePath = "https://images.unsplash.com/photo-1547683905-f686c993aae5?w=800&q=85";
                else if (c.Name.Contains("School") || c.Name.Contains("Meals") || c.Category == "Children")
                    c.ImagePath = "https://images.unsplash.com/photo-1488521787991-ed7bbaae773c?w=800&q=85";
                else if (c.Name.Contains("Scholarship") || c.Name.Contains("Higher Education") || c.Category == "Education")
                    c.ImagePath = "https://images.unsplash.com/photo-1523240795612-9a054b0db644?w=800&q=85";
                else if (c.Name.Contains("Disabled") || c.Name.Contains("Mobility") || c.Category == "Disabled Persons")
                    c.ImagePath = "https://images.unsplash.com/photo-1576765608535-5f04d1e3f289?w=800&q=85";
                else if (c.Name.Contains("Women") || c.Category == "Women")
                    c.ImagePath = "https://images.unsplash.com/photo-1573496359142-b8d87734a5a2?w=800&q=85";
                else if (c.Name.Contains("Youth") || c.Name.Contains("Skill") || c.Category == "Youth")
                    c.ImagePath = "https://images.unsplash.com/photo-1531482615713-2afd69097998?w=800&q=85";
                else if (c.Name.Contains("Elderly") || c.Name.Contains("Senior") || c.Category == "Elderly")
                    c.ImagePath = "https://images.unsplash.com/photo-1571019613454-1cb2f99b2d8b?w=800&q=85";
                else if (c.Name.Contains("Health") || c.Name.Contains("Clinic") || c.Category == "Healthcare")
                    c.ImagePath = "https://images.unsplash.com/photo-1584515979956-d9f6e5d09982?w=800&q=85";
            }

            var allProgs = await context.Programmes.ToListAsync();
            foreach (var p in allProgs)
            {
                if (p.Title.Contains("Vaccination") || p.Title.Contains("Child") || p.Category == "Children")
                    p.ImagePath = "https://images.unsplash.com/photo-1631815589968-fdb09a223b1e?w=800&q=85";
                else if (p.Title.Contains("Coding") || p.Title.Contains("Women") || p.Category == "Women")
                    p.ImagePath = "https://images.unsplash.com/photo-1522202176988-66273c2fd55f?w=800&q=85";
                else if (p.Title.Contains("Sports") || p.Title.Contains("Disability") || p.Category == "Disabled")
                    p.ImagePath = "https://images.unsplash.com/photo-1517649763962-0c623266ddc0?w=800&q=85";
                else if (p.Title.Contains("Senior") || p.Title.Contains("Health Fair") || p.Category == "Elderly")
                    p.ImagePath = "https://images.unsplash.com/photo-1571019613454-1cb2f99b2d8b?w=800&q=85";
                else if (p.Title.Contains("Eco") || p.Title.Contains("Leadership") || p.Category == "Youth")
                    p.ImagePath = "https://images.unsplash.com/photo-1542601906990-b4d3fb778b09?w=800&q=85";
                else if (p.Title.Contains("First-Responder") || p.Title.Contains("Emergency") || p.Category == "Emergency Relief")
                    p.ImagePath = "https://images.unsplash.com/photo-1547683905-f686c993aae5?w=800&q=85";
            }

            var allNgos = await context.NGOs.ToListAsync();
            foreach (var n in allNgos)
            {
                if (n.Name.Contains("Hope Foundation"))
                    n.LogoPath = "https://images.unsplash.com/photo-1593113598332-cd288d649433?w=400&q=80";
                else if (n.Name.Contains("Global Relief"))
                    n.LogoPath = "https://images.unsplash.com/photo-1532629345422-7515f3d16bb0?w=400&q=80";
                else if (n.Name.Contains("Child Bright"))
                    n.LogoPath = "https://images.unsplash.com/photo-1488521787991-ed7bbaae773c?w=400&q=80";
                else if (n.Name.Contains("Senior Haven"))
                    n.LogoPath = "https://images.unsplash.com/photo-1571019613454-1cb2f99b2d8b?w=400&q=80";
                else if (n.Name.Contains("EmpowerWomen"))
                    n.LogoPath = "https://images.unsplash.com/photo-1573496359142-b8d87734a5a2?w=400&q=80";
            }

            var allGallery = await context.GalleryImages.ToListAsync();
            foreach (var g in allGallery)
            {
                if (g.Title.Contains("Clean Water"))
                    g.ImagePath = "https://images.unsplash.com/photo-1509099836639-18ba1795216d?w=800&q=85";
                else if (g.Title.Contains("Child Literacy"))
                    g.ImagePath = "https://images.unsplash.com/photo-1488521787991-ed7bbaae773c?w=800&q=85";
                else if (g.Title.Contains("Emergency Relief"))
                    g.ImagePath = "https://images.unsplash.com/photo-1469571486292-0ba58a3f068b?w=800&q=85";
                else if (g.Title.Contains("Women Micro-Business"))
                    g.ImagePath = "https://images.unsplash.com/photo-1573496359142-b8d87734a5a2?w=800&q=85";
                else if (g.Title.Contains("Dental"))
                    g.ImagePath = "https://images.unsplash.com/photo-1584515979956-d9f6e5d09982?w=800&q=85";
                else if (g.Title.Contains("Tech Incubator"))
                    g.ImagePath = "https://images.unsplash.com/photo-1523240795612-9a054b0db644?w=800&q=85";
            }

            await context.SaveChangesAsync();
        }
    }
}
