import { useEffect, useState } from "react";
import type { UserDto } from "../../Api.ts";
import { api } from "@/apiClient.ts";

export function AccountantEmployees() {
    const [employees, setEmployees] = useState<UserDto[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(false);

    async function loadEmployees() {
        setLoading(true);
        setError(false);

        try {
            const response = await api.api.userGetEmployees();
            setEmployees(response.data);
        } catch (error) {
            console.error(error);
            setError(true);
        } finally {
            setLoading(false);
        }
    }

    useEffect(() => {
        void loadEmployees();
    }, []);

    return (
        <section aria-label="Employees">
            <div className="section-heading">
                <div>
                    <h2>Employees</h2>
                    <p>Read-only employee directory.</p>
                </div>

                <button
                    type="button"
                    className="button secondary"
                    onClick={() => void loadEmployees()}
                    disabled={loading}
                >
                    Refresh
                </button>
            </div>

            {loading && <p className="loading-state">Loading employees...</p>}

            {!loading && error && (
                <p role="alert" className="status status-rejected">
                    Unable to load employees.
                </p>
            )}

            {!loading && !error && employees.length === 0 && (
                <p className="empty-state">No employees found.</p>
            )}

            {!loading && !error && employees.length > 0 && (
                <div className="table-wrapper">
                    <table>
                        <thead>
                        <tr>
                            <th>Username</th>
                            <th>Email</th>
                        </tr>
                        </thead>
                        <tbody>
                        {employees.map(employee => (
                            <tr key={employee.userId}>
                                <td>{employee.username}</td>
                                <td>{employee.email}</td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                </div>
            )}
        </section>
    );
}
