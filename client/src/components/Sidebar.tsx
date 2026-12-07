import { NavLink } from "react-router";
import { useAuth } from "@/AuthContext.tsx";

type IconName = "overview" | "calendar" | "people" | "rules";

type NavItem = {
    to: string;
    label: string;
    icon: IconName;
};

function Icon({ name }: { name: IconName }) {
    return (
        <svg
            width="18"
            height="18"
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            strokeWidth="1.8"
            strokeLinecap="round"
            strokeLinejoin="round"
            aria-hidden="true"
        >
            {name === "overview" && (
                <>
                    <rect x="3" y="3" width="7" height="7" rx="1" />
                    <rect x="14" y="3" width="7" height="7" rx="1" />
                    <rect x="3" y="14" width="7" height="7" rx="1" />
                    <rect x="14" y="14" width="7" height="7" rx="1" />
                </>
            )}

            {name === "calendar" && (
                <>
                    <rect x="3" y="5" width="18" height="16" rx="2" />
                    <path d="M7 3v4M17 3v4M3 10h18" />
                </>
            )}

            {name === "people" && (
                <>
                    <circle cx="9" cy="8" r="3" />
                    <path d="M3 20v-2a6 6 0 0 1 12 0v2" />
                    <path d="M16 5a3 3 0 0 1 0 6" />
                    <path d="M18 14a5 5 0 0 1 3 5v1" />
                </>
            )}

            {name === "rules" && (
                <>
                    <rect x="4" y="3" width="16" height="18" rx="2" />
                    <path d="M8 8h8M8 12h8M8 16h5" />
                </>
            )}
        </svg>
    );
}

export function Sidebar() {
    const { user } = useAuth();

    const links: NavItem[] = [
        {
            to: "/",
            label: "Overview",
            icon: "overview"
        }
    ];

    switch (user?.role) {
        case "Employee":
            links.push({
                to: "/holidays",
                label: "Requests",
                icon: "calendar"
            });
            break;

        case "Accountant":
            links.push({
                to: "/accountant",
                label: "Accountant",
                icon: "people"
            });
            break;

        case "Admin":
            links.push({
                to: "/admin",
                label: "Administration",
                icon: "rules"
            });
            break;
    }

    const initials = (user?.username ?? "U")
        .slice(0, 2)
        .toUpperCase();

    return (
        <>
            <aside className="sidebar">
                <div className="sidebar-brand">
                    <div className="brand-mark">BE</div>
                    <span>ARP</span>
                </div>

                <nav
                    className="sidebar-nav"
                    aria-label="Main navigation"
                >
                    {links.map(item => (
                        <NavLink
                            key={item.to}
                            to={item.to}
                            end={item.to === "/"}
                            className={({ isActive }) =>
                                isActive
                                    ? "nav-link active"
                                    : "nav-link"
                            }
                        >
                            <Icon name={item.icon} />

                            <span className="nav-label">
                                {item.label}
                            </span>
                        </NavLink>
                    ))}
                </nav>

                <div className="sidebar-footer">
                    <div className="user-summary">
                        <div className="avatar">
                            {initials}
                        </div>

                        <div className="user-info">
                            <strong>{user?.username}</strong>
                            <small>{user?.role}</small>
                        </div>
                    </div>
                </div>
            </aside>

            <nav
                className="mobile-nav"
                aria-label="Mobile navigation"
            >
                {links.map(item => (
                    <NavLink
                        key={item.to}
                        to={item.to}
                        end={item.to === "/"}
                        className={({ isActive }) =>
                            isActive ? "active" : ""
                        }
                    >
                        <Icon name={item.icon} />
                        <span>{item.label}</span>
                    </NavLink>
                ))}
            </nav>
        </>
    );
}