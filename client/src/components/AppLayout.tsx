import { Outlet, useLocation } from "react-router";

import { Sidebar } from "@/components/Sidebar.tsx";
import { LogoutButton } from "@/components/LogoutButton.tsx";

const pageTitles: Record<string, string> = {
    "/": "Overview",
    "/holidays": "Holiday requests",
    "/accountant": "Accountant workspace",
    "/admin": "Administration"
};

export function AppLayout() {
    const { pathname } = useLocation();

    const title = pageTitles[pathname] ?? "Overview";

    return (
        <div className="app-shell">
            <Sidebar />

            <main className="main">
                <div className="content">
                    <header className="page-header">
                        <div>
                            <div className="eyebrow">
                                Business Esbjerg
                            </div>

                            <h1>{title}</h1>

                            <p>
                                Absence & Resource Planning
                            </p>
                        </div>

                        <LogoutButton />
                    </header>

                    <Outlet />
                </div>
            </main>
        </div>
    );
}