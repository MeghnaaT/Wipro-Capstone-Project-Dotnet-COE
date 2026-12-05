import axiosClient from '../api/axiosClient';

export const authService = {
  async register(payload) {
    const { data } = await axiosClient.post('/auth/register', payload);
    return data;
  },
  async login(payload) {
    const { data } = await axiosClient.post('/auth/login', payload);
    return data;
  },
  async getProfile() {
    const { data } = await axiosClient.get('/auth/profile');
    return data;
  },
  async updateProfile(payload) {
    const { data } = await axiosClient.put('/auth/profile', payload);
    return data;
  },
  async forgotPassword(email) {
    const { data } = await axiosClient.post('/auth/forgot-password', { email });
    return data;
  },
  async resetPassword(payload) {
    const { data } = await axiosClient.post('/auth/reset-password', payload);
    return data;
  },
  async logout() {
    const { data } = await axiosClient.post('/auth/logout');
    return data;
  },
  async getAllUsers() {
    const { data } = await axiosClient.get('/auth/users');
    return data;
  },
  async assignRole(userId, role) {
    const { data } = await axiosClient.put(`/auth/users/${userId}/role`, { role });
    return data;
  },
  async setUserStatus(userId, isActive) {
    const { data } = await axiosClient.patch(`/auth/users/${userId}/status?isActive=${isActive}`);
    return data;
  },
};
