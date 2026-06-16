SELECT 
    u.FullName,
    u.Email,
    u.Role,
    r.Name AS RoleName,
    u.LastLoginAt,
    u.EmailConfirmed
FROM AspNetUsers u
LEFT JOIN AspNetUserRoles ur ON u.Id = ur.UserId
LEFT JOIN AspNetRoles r ON ur.RoleId = r.Id
ORDER BY r.Name, u.FullName