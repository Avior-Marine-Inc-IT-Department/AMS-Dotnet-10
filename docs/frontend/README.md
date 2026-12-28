# Shared sidebar and navigation

The [top bar](../../AviorCrewMgt.Web/Views/Shared/_Topbar.cshtml) shows parent links and the current page. The Crew list breadcrumb returns to the selected crew member. At narrow widths the trail omits Home when there is a deeper page. The account menu shows the signed-in user's initial, with Account and Logout actions.

The [sign-in page](../../AviorCrewMgt.Web/Views/Account/Login.cshtml) uses the original OLD AMS logo and background without the application navigation. Password visibility and submission feedback use page-specific JavaScript. The form remains usable without JavaScript. Login animation follows the reduced-motion preference.

The [sidebar partial](../../AviorCrewMgt.Web/Views/Shared/_Sidebar.cshtml) is shared by the Razor layout. The upper menu lists available modules. Crew requires a resolved crew scope. Access administration requires SuperAdmin and groups Users, Roles and Groups. Navigation visibility complements the authorization enforced on each endpoint.

The lower menu contains Video Tutorials, User Manuals, Account and Logout for signed-in users. Tutorials currently has no published videos. [User Manuals](../../AviorCrewMgt.Web/Views/Home/Manuals.cshtml) links to the AMS Manual and New Contract Instructions from OLD AMS using the original Google Drive previews. Drive controls access to the files. A separate NEW AMS quick guide covers crew lookup, profiles and navigation. Account shows the signed-in name and links to Privacy for SuperAdmins. Logout submits an antiforgery-protected POST.

The light sidebar uses the OLD AMS compass and blue and orange accents. [Shared CSS](../../AviorCrewMgt.Web/wwwroot/css/site.css) controls layout. [Sidebar JavaScript](../../AviorCrewMgt.Web/wwwroot/js/site.js) stores only the compact preference in local storage. Below 768px, Menu toggles the navigation independently. Escape closes the mobile menu or compact submenu. Without JavaScript, expanded navigation remains available.
