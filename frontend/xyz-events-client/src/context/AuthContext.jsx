import { createContext, useCallback, useEffect, useState } from 'react';
import { authService } from '../services/authService';

export const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [token, setToken] = useState(() => localStorage.getItem('xyz_access_token'));
  const [user, setUser] = useState(() => {
    const raw = localStorage.getItem('xyz_user');
    try {
      return raw ? JSON.parse(raw) : null;
    } catch {
      return null;
    }
  });
  const [loading, setLoading] = useState(Boolean(token));

  const persistAuth = useCallback((authUser, accessToken) => {
    localStorage.setItem('xyz_access_token', accessToken);
    localStorage.setItem('xyz_user', JSON.stringify(authUser));
    setToken(accessToken);
    setUser(authUser);
  }, []);

  const clearAuth = useCallback(() => {
    localStorage.removeItem('xyz_access_token');
    localStorage.removeItem('xyz_user');
    setToken(null);
    setUser(null);
  }, []);

  const refreshProfile = useCallback(async () => {
    if (!localStorage.getItem('xyz_access_token')) {
      setLoading(false);
      return;
    }
    try {
      const profile = await authService.getProfile();
      localStorage.setItem('xyz_user', JSON.stringify(profile));
      setUser(profile);
    } catch {
      clearAuth();
    } finally {
      setLoading(false);
    }
  }, [clearAuth]);

  useEffect(() => {
    refreshProfile();
  }, [refreshProfile]);

  const login = async (credentials) => {
    const data = await authService.login(credentials);
    persistAuth(data.user, data.accessToken);
    return data;
  };

  const register = async (payload) => {
    const data = await authService.register(payload);
    persistAuth(data.user, data.accessToken);
    return data;
  };

  const logout = async () => {
    try {
      if (token) await authService.logout();
    } catch {
      // Ignore network errors on logout; always clear client state
    } finally {
      clearAuth();
    }
  };

  return (
    <AuthContext.Provider
      value={{
        user,
        token,
        role: user?.role || null,
        isAuthenticated: Boolean(token && user),
        loading,
        login,
        register,
        logout,
        refreshProfile,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}
