export interface CurrentUser {
  id: string;
  name: string;
  username: string;
  roles: string[];
}

export interface ApiResponse<T = any> {
  data?: T;
  items?: T[];
  results?: T[];
  message?: string;
  success?: boolean;
}
