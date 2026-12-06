import { useEffect, useState } from "react";
import type { UserDto } from "../../Api.ts";
import { api } from "@/apiClient.ts";

export function AdminEmployees() {
    const [users, setUsers] = useState<UserDto[]>([]);
    const [selectedEmployeeId, setSelectedEmployeeId] = useState<string | null>(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(false);

    async function loadUsers() {
        setLoading(true);
        setError(false);

        try {
            const response = await api.api.userGetUsers();
            setUsers(response.data);
        } catch (error) {
            console.error(error);
            setError(true);
        } finally {
            setLoading(false);
        }
    }

    useEffect(() => {
        void loadUsers();
    }, []);

    const selectedEmployee = users.find(
        user => user.userId === selectedEmployeeId && user.role === "Employee"
    );

    return (
        <div>
            <div className="section-heading">
                <div>
                    <h2>Users</h2>
                    <p>View all accounts and select an employee to manage.</p>
                </div>

                <button
                    type="button"
                    className="button secondary"
                    onClick={() => void loadUsers()}
                    disabled={loading}
                >
                    Refresh
                </button>
            </div>

            {loading && <p className="loading-state">Loading users...</p>}

            {!loading && error && (
                <p role="alert" className="status status-rejected">
                    Unable to load users.
                </p>
            )}

            {!loading && !error && users.length === 0 && (
                <p className="empty-state">No users found.</p>
            )}

            {!loading && !error && users.length > 0 && (
                <div className="table-wrapper">
                    <table>
                        <thead>
                        <tr>
                            <th>Username</th>
                            <th>Email</th>
                            <th>Role</th>
                            <th>Action</th>
                        </tr>
                        </thead>
                        <tbody>
                        {users.map(user => (
                            <tr key={user.userId}>
                                <td>{user.username}</td>
                                <td>{user.email}</td>
                                <td>{user.role}</td>
                                <td>
                                    {user.role === "Employee" && user.userId && (
                                        <button
                                            type="button"
                                            className="button secondary"
                                            aria-pressed={selectedEmployeeId === user.userId}
                                            onClick={() => setSelectedEmployeeId(user.userId ?? null)}
                                        >
                                            {selectedEmployeeId === user.userId
                                                ? "Selected"
                                                : "Manage"}
                                        </button>
                                    )}
                                </td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                </div>
            )}

            {selectedEmployee && !error && (
                <p className="muted" style={{ marginTop: 16 }}>
                    Selected employee: {selectedEmployee.username}
                </p>
            )}
        </div>
    );
}
